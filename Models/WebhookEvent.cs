using System;

namespace Fiscalapi.Models
{
    /// <summary>
    /// Un evento de webhook de FiscalAPI: el mismo sobre para todo tipo de evento. Lo devuelve <c>Webhook.Verify</c>
    /// (<see cref="Fiscalapi.Webhooks.Webhook"/>) después de validar la firma. Es una notificación ligera: para el estado
    /// autoritativo del recurso (el orden de llegada no está garantizado), consulte
    /// <see cref="WebhookEventData.RelatedObject"/> con el servicio de su tipo (por ejemplo <c>Invoices.GetByIdAsync</c>).
    /// </summary>
    public class WebhookEvent
    {
        /// <summary>
        /// Id del evento; es también el header <c>webhook-id</c> y no cambia entre reintentos: úselo para descartar
        /// entregas repetidas.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Tipo de evento (ver <see cref="WebhookEventTypes"/>). Es texto y no un enum: un tipo que esta versión del SDK no
        /// conoce llega tal cual, sin error, y se ignora.
        /// </summary>
        public string Type { get; set; }

        /// <summary>Momento del cambio de estado, en UTC (<see cref="DateTimeKind.Utc"/>), al segundo.</summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>Persona del tenant dueña del recurso; null si el recurso no tiene una (factura emitida por valores).</summary>
        public string PersonId { get; set; }

        /// <summary>El recurso que cambió y sus estados.</summary>
        public WebhookEventData Data { get; set; }
    }

    /// <summary>Datos de un <see cref="WebhookEvent"/>.</summary>
    public class WebhookEventData
    {
        /// <summary>El recurso que cambió de estado.</summary>
        public WebhookRelatedObject RelatedObject { get; set; }

        /// <summary>
        /// Estado al que llegó el recurso, con los códigos públicos de la API v4 (factura <c>V</c>, <c>C</c>, <c>X</c>;
        /// solicitud de descarga <c>1</c>, <c>2</c>, <c>3</c>, <c>-1</c>; regla de descarga <c>1</c>..<c>4</c>, <c>-1</c>);
        /// null si el tipo de evento no lo lleva. En <c>credit_balance.*</c> es el nivel del saldo: <c>normal</c>,
        /// <c>low</c>, <c>critical</c> o <c>depleted</c>. En <c>usage_order.*</c> es el estado de la orden: <c>open</c>,
        /// <c>paid</c>, <c>waived</c> o <c>uncollectible</c>. En <c>billing_scheme.*</c> es el esquema de cobro:
        /// <c>Prepaid</c> o <c>PayAsYouGo</c>.
        /// </summary>
        public string Status { get; set; }

        /// <summary>Estado del que salió el recurso, con los mismos códigos que <see cref="Status"/>; null si no aplica.</summary>
        public string PreviousStatus { get; set; }

        /// <summary>
        /// El motivo del cambio; null en los demás eventos. En <see cref="WebhookEventTypes.InvoiceCancellationRejected"/>,
        /// por qué no procedió la cancelación. En <see cref="WebhookEventTypes.UsageOrderPaid"/>, la vía del pago:
        /// <c>automaticCharge</c> o <c>checkout</c>. En <c>billing_scheme.*</c>, por qué cambió el esquema:
        /// <c>accepted</c>, <c>restored</c>, <c>overdue</c>, <c>uncollectible</c> o <c>ended</c>.
        /// </summary>
        public string Reason { get; set; }

        /// <summary>Código del tipo de crédito (<c>stamp</c>, <c>validation</c>, <c>ticket</c>) en los eventos <c>credit_balance.*</c>; null en los demás.</summary>
        public string CreditType { get; set; }
    }

    /// <summary>El recurso al que se refiere un <see cref="WebhookEvent"/>.</summary>
    public class WebhookRelatedObject
    {
        /// <summary>Id del recurso: el que reciben los <c>GetByIdAsync</c> de los servicios del SDK.</summary>
        public string Id { get; set; }

        /// <summary>
        /// Tipo de recurso: <c>invoice</c>, <c>download_request</c>, <c>download_rule</c>, <c>person</c>, <c>usage_order</c>
        /// (<c>Url</c> <c>/api/v4/pay-as-you-go/orders/{id}</c>) o <c>webhook</c> (el de
        /// <see cref="WebhookEventTypes.WebhookTest"/>); el conjunto puede crecer.
        /// </summary>
        public string Type { get; set; }

        /// <summary>
        /// Ruta relativa del GET v4 del recurso (por ejemplo <c>/api/v4/invoices/{id}</c>), sin host: el mismo evento es
        /// idéntico en pruebas y en producción. Para leer el recurso use su servicio con <see cref="Id"/>.
        /// </summary>
        public string Url { get; set; }
    }

    /// <summary>
    /// Tipos de evento de webhook, como llegan en <see cref="WebhookEvent.Type"/>. Los de un cambio de estado nombran el
    /// estado al que llegó el recurso. Son una ayuda para comparar: el catálogo puede crecer y un tipo desconocido se ignora.
    /// Los <c>usage_order.*</c> y <c>billing_scheme.*</c> son de selección explícita: un webhook con <c>*</c> no los
    /// recibe; hay que listarlos en sus eventos.
    /// </summary>
    public static class WebhookEventTypes
    {
        /// <summary>La factura pasó de vigente a cancelación en proceso (<c>V</c> → <c>C</c>).</summary>
        public const string InvoiceCancellationRequested = "invoice.cancellation_requested";

        /// <summary>La cancelación en proceso terminó y la factura quedó cancelada (<c>C</c> → <c>X</c>).</summary>
        public const string InvoiceCanceled = "invoice.canceled";

        /// <summary>La cancelación en proceso se rechazó y la factura volvió a vigente (<c>C</c> → <c>V</c>).</summary>
        public const string InvoiceCancellationRejected = "invoice.cancellation_rejected";

        /// <summary>Fiscalapi confirmó el timbrado de una factura cuya respuesta pudo no llegar; la factura está vigente (→ <c>V</c>).</summary>
        public const string InvoiceRecovered = "invoice.recovered";

        /// <summary>La solicitud de descarga masiva terminó con éxito (→ <c>3</c>).</summary>
        public const string DownloadRequestCompleted = "download_request.completed";

        /// <summary>
        /// La solicitud de descarga masiva se abandonó (→ <c>-1</c>). No implica un error: el motivo está en la solicitud
        /// (<c>DownloadRequests.GetByIdAsync</c>).
        /// </summary>
        public const string DownloadRequestAbandoned = "download_request.abandoned";

        /// <summary>La regla de descarga masiva quedó suspendida (<c>2</c> → <c>4</c>).</summary>
        public const string DownloadRuleSuspended = "download_rule.suspended";

        /// <summary>
        /// Prueba de un webhook: no se suscribe; llega solo al pulsar "Enviar prueba" (<c>POST /api/v4/webhooks/{id}/test</c>),
        /// y solo a ese webhook. Su <see cref="WebhookEventData.RelatedObject"/> es el webhook mismo (<c>Type</c>
        /// <c>webhook</c>, <c>Url</c> <c>/api/v4/webhooks/{id}</c>), sin persona ni estados.
        /// </summary>
        public const string WebhookTest = "webhook.test";

        /// <summary>El saldo de un tipo de crédito bajó al nivel <c>low</c>; el tipo está en <see cref="WebhookEventData.CreditType"/>.</summary>
        public const string CreditBalanceLow = "credit_balance.low";

        /// <summary>El saldo de un tipo de crédito llegó al nivel <c>critical</c>; el tipo está en <see cref="WebhookEventData.CreditType"/>.</summary>
        public const string CreditBalanceCritical = "credit_balance.critical";

        /// <summary>El saldo de un tipo de crédito se agotó (<c>depleted</c>); el tipo está en <see cref="WebhookEventData.CreditType"/>.</summary>
        public const string CreditBalanceDepleted = "credit_balance.depleted";

        /// <summary>
        /// La orden de pago por uso quedó abierta (<c>open</c>): nació con cargo o una reversa de su pago la reabrió. El
        /// recurso es la orden (<c>usage_order</c>). De selección explícita.
        /// </summary>
        public const string UsageOrderOpen = "usage_order.open";

        /// <summary>
        /// La orden de pago por uso se pagó (<c>paid</c>); <see cref="WebhookEventData.Reason"/> dice la vía:
        /// <c>automaticCharge</c> o <c>checkout</c>. De selección explícita.
        /// </summary>
        public const string UsageOrderPaid = "usage_order.paid";

        /// <summary>FiscalAPI condonó la orden de pago por uso (<c>waived</c>). De selección explícita.</summary>
        public const string UsageOrderWaived = "usage_order.waived";

        /// <summary>Una disputa perdida dejó la orden de pago por uso sin pagar (<c>uncollectible</c>). De selección explícita.</summary>
        public const string UsageOrderUncollectible = "usage_order.uncollectible";

        /// <summary>
        /// El tenant pasó al esquema de pago por uso (<c>PayAsYouGo</c>); <see cref="WebhookEventData.Reason"/> es
        /// <c>accepted</c> o <c>restored</c>. El recurso es el owner del tenant (<c>person</c>). De selección explícita.
        /// </summary>
        public const string BillingSchemePayAsYouGo = "billing_scheme.pay_as_you_go";

        /// <summary>
        /// El tenant pasó a prepago (<c>Prepaid</c>); <see cref="WebhookEventData.Reason"/> es <c>overdue</c>,
        /// <c>uncollectible</c> o <c>ended</c>. El recurso es el owner del tenant (<c>person</c>). De selección explícita.
        /// </summary>
        public const string BillingSchemePrepaid = "billing_scheme.prepaid";
    }
}
