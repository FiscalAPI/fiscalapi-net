using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Fiscalapi.Models;
using Fiscalapi.Webhooks;

namespace Fiscalapi.Tests;

/// <summary>
/// Interoperabilidad con el back: una entrega firmada como la firma WebhookSigner de fapi-back (dos secretos durante una
/// rotación, el vigente primero) y con el sobre tal como lo serializa WebhookEnvelopeSerializer (camelCase, sin espacios,
/// createdAt al segundo con Z y las nulas presentes) verifica con Webhook.Verify y se lee completa en WebhookEvent.
/// </summary>
public class WebhookBackInteropTests
{
    private const string EventId = "0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13";
    private const string PersonId = "4b1c2d3e-0000-4000-8000-000000000002";
    private const string InvoiceId = "9f8e7d6c-0000-4000-8000-0000000000a1";
    private const string DownloadRequestId = "3c2b1a09-0000-4000-8000-0000000000b7";
    private const long Timestamp = 1791830873; // 2026-10-12T18:47:53Z, el createdAt de los sobres

    // Los sobres de WebhookEnvelopeTests de fapi-back, con ids fijos.
    private const string CanceledInvoiceBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"invoice.canceled","createdAt":"2026-10-12T18:47:53Z","personId":"4b1c2d3e-0000-4000-8000-000000000002","data":{"relatedObject":{"id":"9f8e7d6c-0000-4000-8000-0000000000a1","type":"invoice","url":"/api/v4/invoices/9f8e7d6c-0000-4000-8000-0000000000a1"},"status":"X","previousStatus":"C","reason":null,"creditType":null}}""";

    private const string RejectedCancellationBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"invoice.cancellation_rejected","createdAt":"2026-10-12T18:47:53Z","personId":"4b1c2d3e-0000-4000-8000-000000000002","data":{"relatedObject":{"id":"9f8e7d6c-0000-4000-8000-0000000000a1","type":"invoice","url":"/api/v4/invoices/9f8e7d6c-0000-4000-8000-0000000000a1"},"status":"V","previousStatus":"C","reason":"rejectedByRecipient","creditType":null}}""";

    private const string CompletedDownloadRequestBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"download_request.completed","createdAt":"2026-10-12T18:47:53Z","personId":null,"data":{"relatedObject":{"id":"3c2b1a09-0000-4000-8000-0000000000b7","type":"download_request","url":"/api/v4/download-requests/3c2b1a09-0000-4000-8000-0000000000b7"},"status":null,"previousStatus":null,"reason":null,"creditType":null}}""";

    private const string CreditBalanceOwnerId = "rl-test-wh011-owner-a000000000000000";

    private const string CreditBalanceCriticalBody =
        """{"id":"52bc066d-78dd-4210-ad20-8043aeff257d","type":"credit_balance.critical","createdAt":"2026-12-02T12:42:38Z","personId":"rl-test-wh011-owner-a000000000000000","data":{"relatedObject":{"id":"rl-test-wh011-owner-a000000000000000","type":"person","url":"/api/v4/people/rl-test-wh011-owner-a000000000000000"},"status":"critical","previousStatus":"low","reason":null,"creditType":"stamp"}}""";

    // Los sobres del pago por uso: la orden en usage_order.* y el owner del tenant en billing_scheme.*.
    private const string UsageOrderId = "7e1d2c3b-0000-4000-8000-0000000000d4";

    private const string PaidUsageOrderBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"usage_order.paid","createdAt":"2026-10-12T18:47:53Z","personId":"4b1c2d3e-0000-4000-8000-000000000002","data":{"relatedObject":{"id":"7e1d2c3b-0000-4000-8000-0000000000d4","type":"usage_order","url":"/api/v4/pay-as-you-go/orders/7e1d2c3b-0000-4000-8000-0000000000d4"},"status":"paid","previousStatus":"open","reason":"automaticCharge","creditType":null}}""";

    private const string PrepaidBillingSchemeBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"billing_scheme.prepaid","createdAt":"2026-10-12T18:47:53Z","personId":"4b1c2d3e-0000-4000-8000-000000000002","data":{"relatedObject":{"id":"4b1c2d3e-0000-4000-8000-000000000002","type":"person","url":"/api/v4/people/4b1c2d3e-0000-4000-8000-000000000002"},"status":"Prepaid","previousStatus":"PayAsYouGo","reason":"overdue","creditType":null}}""";

    // El sobre de "Enviar prueba" del back (POST /api/v4/webhooks/{id}/test): el recurso es el webhook mismo.
    private const string WebhookId = "6a5b4c3d-0000-4000-8000-0000000000c9";

    private const string WebhookTestBody =
        """{"id":"0f6b2c1e-7d3a-4e8b-9c51-2a4d6e8f0b13","type":"webhook.test","createdAt":"2026-10-12T18:47:53Z","personId":null,"data":{"relatedObject":{"id":"6a5b4c3d-0000-4000-8000-0000000000c9","type":"webhook","url":"/api/v4/webhooks/6a5b4c3d-0000-4000-8000-0000000000c9"},"status":null,"previousStatus":null,"reason":null,"creditType":null}}""";

    private static readonly DateTimeOffset DeliveredAt = DateTimeOffset.FromUnixTimeSeconds(Timestamp);

    [Fact]
    public void A_back_delivery_signed_during_a_rotation_verifies_with_either_secret_and_reads_every_field()
    {
        var current = BackWebhookSigner.GenerateSecret();
        var previous = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, CanceledInvoiceBody, current, previous);

        foreach (var receiverSecret in new[] { current, previous })
        {
            var webhookEvent = Webhook.Verify(headers, CanceledInvoiceBody, new[] { receiverSecret },
                Webhook.DefaultTolerance, DeliveredAt);

            Assert.Equal(EventId, webhookEvent.Id);
            Assert.Equal(WebhookEventTypes.InvoiceCanceled, webhookEvent.Type);
            Assert.Equal(new DateTime(2026, 10, 12, 18, 47, 53, DateTimeKind.Utc), webhookEvent.CreatedAt);
            Assert.Equal(DateTimeKind.Utc, webhookEvent.CreatedAt.Kind);
            Assert.Equal(PersonId, webhookEvent.PersonId);
            Assert.Equal(InvoiceId, webhookEvent.Data.RelatedObject.Id);
            Assert.Equal("invoice", webhookEvent.Data.RelatedObject.Type);
            Assert.Equal("/api/v4/invoices/" + InvoiceId, webhookEvent.Data.RelatedObject.Url);
            Assert.Equal("X", webhookEvent.Data.Status);
            Assert.Equal("C", webhookEvent.Data.PreviousStatus);
            Assert.Null(webhookEvent.Data.Reason);
            Assert.Null(webhookEvent.Data.CreditType);
        }
    }

    [Fact]
    public void A_back_credit_balance_event_reads_its_levels_person_and_credit_type()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers("52bc066d-78dd-4210-ad20-8043aeff257d", Timestamp,
            CreditBalanceCriticalBody, secret);

        var webhookEvent = Webhook.Verify(headers, CreditBalanceCriticalBody, new[] { secret },
            Webhook.DefaultTolerance, DeliveredAt);

        Assert.Equal(WebhookEventTypes.CreditBalanceCritical, webhookEvent.Type);
        Assert.Equal(CreditBalanceOwnerId, webhookEvent.PersonId);
        Assert.Equal("critical", webhookEvent.Data.Status);
        Assert.Equal("low", webhookEvent.Data.PreviousStatus);
        Assert.Equal("stamp", webhookEvent.Data.CreditType);
        Assert.Equal("person", webhookEvent.Data.RelatedObject.Type);
        Assert.Equal(CreditBalanceOwnerId, webhookEvent.Data.RelatedObject.Id);
        Assert.Equal("/api/v4/people/" + CreditBalanceOwnerId, webhookEvent.Data.RelatedObject.Url);
    }

    [Fact]
    public void A_back_usage_order_event_reads_the_order_its_statuses_and_the_payment_reason()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, PaidUsageOrderBody, secret);

        var webhookEvent = Webhook.Verify(headers, PaidUsageOrderBody, new[] { secret }, Webhook.DefaultTolerance,
            DeliveredAt);

        Assert.Equal(WebhookEventTypes.UsageOrderPaid, webhookEvent.Type);
        Assert.Equal(PersonId, webhookEvent.PersonId);
        Assert.Equal(UsageOrderId, webhookEvent.Data.RelatedObject.Id);
        Assert.Equal("usage_order", webhookEvent.Data.RelatedObject.Type);
        Assert.Equal("/api/v4/pay-as-you-go/orders/" + UsageOrderId, webhookEvent.Data.RelatedObject.Url);
        Assert.Equal("paid", webhookEvent.Data.Status);
        Assert.Equal("open", webhookEvent.Data.PreviousStatus);
        Assert.Equal("automaticCharge", webhookEvent.Data.Reason);
        Assert.Null(webhookEvent.Data.CreditType);
    }

    [Fact]
    public void A_back_billing_scheme_event_reads_the_owner_the_schemes_and_the_reason()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, PrepaidBillingSchemeBody, secret);

        var webhookEvent = Webhook.Verify(headers, PrepaidBillingSchemeBody, new[] { secret },
            Webhook.DefaultTolerance, DeliveredAt);

        Assert.Equal(WebhookEventTypes.BillingSchemePrepaid, webhookEvent.Type);
        Assert.Equal(PersonId, webhookEvent.PersonId);
        Assert.Equal(PersonId, webhookEvent.Data.RelatedObject.Id);
        Assert.Equal("person", webhookEvent.Data.RelatedObject.Type);
        Assert.Equal("/api/v4/people/" + PersonId, webhookEvent.Data.RelatedObject.Url);
        Assert.Equal("Prepaid", webhookEvent.Data.Status);
        Assert.Equal("PayAsYouGo", webhookEvent.Data.PreviousStatus);
        Assert.Equal("overdue", webhookEvent.Data.Reason);
    }

    [Fact]
    public void A_rejected_cancellation_carries_the_reason()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, RejectedCancellationBody, secret);

        var webhookEvent = Webhook.Verify(headers, RejectedCancellationBody, new[] { secret },
            Webhook.DefaultTolerance, DeliveredAt);

        Assert.Equal(WebhookEventTypes.InvoiceCancellationRejected, webhookEvent.Type);
        Assert.Equal("V", webhookEvent.Data.Status);
        Assert.Equal("C", webhookEvent.Data.PreviousStatus);
        Assert.Equal("rejectedByRecipient", webhookEvent.Data.Reason);
    }

    [Fact]
    public void A_back_delivery_without_person_or_statuses_reads_them_as_null()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, CompletedDownloadRequestBody, secret);

        var webhookEvent = Webhook.Verify(headers, CompletedDownloadRequestBody, new[] { secret },
            Webhook.DefaultTolerance, DeliveredAt);

        Assert.Equal(WebhookEventTypes.DownloadRequestCompleted, webhookEvent.Type);
        Assert.Null(webhookEvent.PersonId);
        Assert.Equal(DownloadRequestId, webhookEvent.Data.RelatedObject.Id);
        Assert.Equal("download_request", webhookEvent.Data.RelatedObject.Type);
        Assert.Equal("/api/v4/download-requests/" + DownloadRequestId, webhookEvent.Data.RelatedObject.Url);
        Assert.Null(webhookEvent.Data.Status);
        Assert.Null(webhookEvent.Data.PreviousStatus);
    }

    [Fact]
    public void An_unknown_type_and_unknown_fields_are_read_without_error()
    {
        const string body =
            """{"id":"evt_1","type":"invoice.future_state","createdAt":"2026-10-12T18:47:53Z","personId":null,"extra":1,"data":{"relatedObject":{"id":"r1","type":"future_resource","url":"/api/v4/future/r1","extra":true},"status":"Z","previousStatus":null}}""";
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers("evt_1", Timestamp, body, secret);

        var webhookEvent = Webhook.Verify(headers, body, new[] { secret }, Webhook.DefaultTolerance, DeliveredAt);

        Assert.Equal("invoice.future_state", webhookEvent.Type);
        Assert.Equal("future_resource", webhookEvent.Data.RelatedObject.Type);
    }

    [Fact]
    public void A_back_webhook_test_delivery_points_to_the_webhook_without_person_or_statuses()
    {
        var secret = BackWebhookSigner.GenerateSecret();
        var headers = BackWebhookSigner.Headers(EventId, Timestamp, WebhookTestBody, secret);

        var webhookEvent = Webhook.Verify(headers, WebhookTestBody, new[] { secret }, Webhook.DefaultTolerance,
            DeliveredAt);

        Assert.Equal(WebhookEventTypes.WebhookTest, webhookEvent.Type);
        Assert.Null(webhookEvent.PersonId);
        Assert.Equal(WebhookId, webhookEvent.Data.RelatedObject.Id);
        Assert.Equal("webhook", webhookEvent.Data.RelatedObject.Type);
        Assert.Equal("/api/v4/webhooks/" + WebhookId, webhookEvent.Data.RelatedObject.Url);
        Assert.Null(webhookEvent.Data.Status);
        Assert.Null(webhookEvent.Data.PreviousStatus);
    }

    [Fact]
    public void The_event_type_constants_are_the_types_of_the_back()
    {
        Assert.Equal("webhook.test", WebhookEventTypes.WebhookTest);
        Assert.Equal("invoice.cancellation_requested", WebhookEventTypes.InvoiceCancellationRequested);
        Assert.Equal("invoice.canceled", WebhookEventTypes.InvoiceCanceled);
        Assert.Equal("invoice.cancellation_rejected", WebhookEventTypes.InvoiceCancellationRejected);
        Assert.Equal("invoice.recovered", WebhookEventTypes.InvoiceRecovered);
        Assert.Equal("download_request.completed", WebhookEventTypes.DownloadRequestCompleted);
        Assert.Equal("download_request.abandoned", WebhookEventTypes.DownloadRequestAbandoned);
        Assert.Equal("download_rule.suspended", WebhookEventTypes.DownloadRuleSuspended);
        Assert.Equal("credit_balance.low", WebhookEventTypes.CreditBalanceLow);
        Assert.Equal("credit_balance.critical", WebhookEventTypes.CreditBalanceCritical);
        Assert.Equal("credit_balance.depleted", WebhookEventTypes.CreditBalanceDepleted);
        Assert.Equal("usage_order.open", WebhookEventTypes.UsageOrderOpen);
        Assert.Equal("usage_order.paid", WebhookEventTypes.UsageOrderPaid);
        Assert.Equal("usage_order.waived", WebhookEventTypes.UsageOrderWaived);
        Assert.Equal("usage_order.uncollectible", WebhookEventTypes.UsageOrderUncollectible);
        Assert.Equal("billing_scheme.pay_as_you_go", WebhookEventTypes.BillingSchemePayAsYouGo);
        Assert.Equal("billing_scheme.prepaid", WebhookEventTypes.BillingSchemePrepaid);
    }
}

/// <summary>
/// La firma de WebhookSigner de fapi-back, copiada sin depender del back: HMAC-SHA256 sobre {id}.{timestamp}.{body} en
/// UTF-8 con los bytes base64 del secreto (sin whsec_), una firma "v1,&lt;base64&gt;" por secreto unidas por un espacio.
/// </summary>
internal static class BackWebhookSigner
{
    private const string SecretPrefix = "whsec_";

    /// <summary>Un secreto como WebhookSecret.Generate del back: whsec_ + 32 bytes aleatorios en base64.</summary>
    public static string GenerateSecret() => SecretPrefix + Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

    public static string Sign(string id, long timestamp, string body, params string[] secrets)
    {
        var content = Encoding.UTF8.GetBytes($"{id}.{timestamp.ToString(CultureInfo.InvariantCulture)}.{body}");
        return string.Join(' ', secrets.Select(secret =>
            "v1," + Convert.ToBase64String(HMACSHA256.HashData(KeyBytes(secret), content))));
    }

    public static Dictionary<string, string> Headers(string id, long timestamp, string body, params string[] secrets) => new()
    {
        ["webhook-id"] = id,
        ["webhook-timestamp"] = timestamp.ToString(CultureInfo.InvariantCulture),
        ["webhook-signature"] = Sign(id, timestamp, body, secrets)
    };

    private static byte[] KeyBytes(string secret) => Convert.FromBase64String(secret.Substring(SecretPrefix.Length));
}
