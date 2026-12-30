using Fiscalapi.Models;
using Fiscalapi.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Fiscalapi.Tests;

/// <summary>
/// El método de pago por omisión depende del tipo de comprobante: el SAT no lo admite en pago (P) ni en traslado (T). La
/// factura pagada envía un solo subtotal y los pagos solo viajan en Complement.Payment.
/// </summary>
public class PaymentInvoiceDefaultsTests
{
    // El mismo serializador de FiscalApiHttpClient.
    private static readonly JsonSerializerSettings SdkSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        NullValueHandling = NullValueHandling.Ignore
    };

    private static async Task<JObject> SendAsync(Invoice invoice)
    {
        var api = new FakeApi();
        await new InvoiceService(api.HttpClient, FakeApi.ApiVersion).CreateAsync(invoice);
        return JObject.Parse(Assert.Single(api.Requests).Body!);
    }

    private static Invoice PaymentInvoice(PaidInvoice paid) => new()
    {
        TypeCode = "P",
        Complement = new Complement { Payment = new InvoicePayment { PaidInvoices = new List<PaidInvoice> { paid } } }
    };

    private static JObject PaidInvoiceOf(JObject sent) => (JObject)sent["complement"]!["payment"]!["paidInvoices"]![0]!;

    [Theory]
    [InlineData("P")]
    [InlineData("T")]
    public async Task Without_a_payment_method_payment_and_transfer_invoices_do_not_send_it(string typeCode)
    {
        var sent = await SendAsync(new Invoice { TypeCode = typeCode });

        Assert.False(sent.ContainsKey("paymentMethodCode"));
    }

    [Theory]
    [InlineData("I")]
    [InlineData("E")]
    [InlineData("N")]
    public async Task Without_a_payment_method_the_other_invoices_send_PUE(string typeCode)
    {
        var sent = await SendAsync(new Invoice { TypeCode = typeCode });

        Assert.Equal("PUE", sent.Value<string>("paymentMethodCode"));
    }

    [Theory]
    [InlineData("I", "PPD")]
    [InlineData("P", "PUE")]
    public async Task An_assigned_payment_method_is_sent_as_is(string typeCode, string paymentMethodCode)
    {
        var sent = await SendAsync(new Invoice { PaymentMethodCode = paymentMethodCode, TypeCode = typeCode });

        Assert.Equal(paymentMethodCode, sent.Value<string>("paymentMethodCode"));
    }

    [Theory]
    [InlineData("I")]
    [InlineData("E")]
    public async Task A_payment_method_assigned_as_null_is_not_replaced_by_PUE(string typeCode)
    {
        var sent = await SendAsync(new Invoice { TypeCode = typeCode, PaymentMethodCode = null });

        Assert.False(sent.ContainsKey("paymentMethodCode"));
    }

    [Theory]
    [InlineData("P", null)]
    [InlineData("T", null)]
    [InlineData("I", "PPD")]
    public void The_payment_method_of_a_response_is_read_as_is(string typeCode, string? paymentMethodCode)
    {
        var json = JsonConvert.SerializeObject(new { typeCode, paymentMethodCode });

        Assert.Equal(paymentMethodCode, JsonConvert.DeserializeObject<Invoice>(json, SdkSettings)!.PaymentMethodCode);
    }

    [Fact]
    public async Task The_paid_invoice_sends_its_subtotal_once()
    {
        var sent = PaidInvoiceOf(await SendAsync(PaymentInvoice(new PaidInvoice { SubTotal = 1000m })));

        var subtotal = Assert.Single(sent.Properties(), p => p.Name.ToLowerInvariant() == "subtotal");
        Assert.Equal(("subTotal", 1000m), (subtotal.Name, (decimal)subtotal.Value));
    }

    [Fact]
    public async Task The_obsolete_subtotal_is_sent_as_SubTotal()
    {
#pragma warning disable CS0618
        var sent = PaidInvoiceOf(await SendAsync(PaymentInvoice(new PaidInvoice { Subtotal = 1000m })));
#pragma warning restore CS0618

        Assert.Equal(1000m, sent.Value<decimal>("subTotal"));
    }

    [Theory]
    [InlineData("subTotal")]
    [InlineData("subtotal")]
    public void The_subtotal_is_read_with_either_spelling(string property)
    {
        var paid = JsonConvert.DeserializeObject<PaidInvoice>($"{{\"{property}\":1000}}", SdkSettings)!;

        Assert.Equal(1000m, paid.SubTotal);
    }

    [Fact]
    public void The_invoice_has_payments_only_in_its_complement()
    {
        Assert.DoesNotContain(typeof(Invoice).GetProperties().Select(p => p.Name), name => name == "Payments");
    }
}
