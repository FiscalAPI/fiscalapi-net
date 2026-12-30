using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using Fiscalapi.Common;

namespace Fiscalapi.Models
{
    public class Invoice : BaseDto
    {
        private string _paymentMethodCode;
        private bool _paymentMethodCodeAssigned;

        public string VersionCode { get; set; } = "4.0";
        public string Series { get; set; }
        public string Number { get; set; }

        [JsonIgnore] public DateTime Date { get; set; }

        [JsonProperty("Date")]
        public string InvoiceDate
        {
            get => Date.ToString(SdkConstants.SatDateFormat);
            private set => Date = DateTime.Parse(value);
        }

        public string PaymentFormCode { get; set; }
        public string CurrencyCode { get; set; } = "MXN";
        public string TypeCode { get; set; } = "I";
        public string ExpeditionZipCode { get; set; }
        public string ExportCode { get; set; } = "01";
        public InvoiceIssuer Issuer { get; set; }
        public InvoiceRecipient Recipient { get; set; }
        public List<RelatedInvoice> RelatedInvoices { get; set; }
        public List<InvoiceItem> Items { get; set; }
        public GlobalInformation GlobalInformation { get; set; }
        public Addendum Addendum { get; set; }

        // Nullable or optional properties in some invoices
        /// <summary>
        /// Tipo de cambio. Obligatorio con una moneda distinta de MXN y XXX: el del día de la operación. Con MXN y XXX puede
        /// omitirse. El SDK no supone un valor.
        /// </summary>
        [JsonConverter(typeof(NullableDecimalJsonConverter))]
        public decimal? ExchangeRate { get; set; }

        public string PaymentConditions { get; set; }
        public string PacConfirmation { get; set; }

        /// <summary>
        /// Método de pago, del catálogo c_MetodoPago del SAT. Sin asignarlo vale PUE, salvo en los comprobantes de pago (P) y
        /// de traslado (T): el SAT no lo admite en ellos y no se envía. Un null asignado tampoco se envía.
        /// </summary>
        public string PaymentMethodCode
        {
            get => _paymentMethodCodeAssigned ? _paymentMethodCode : TypeCode == "P" || TypeCode == "T" ? null : "PUE";
            set
            {
                _paymentMethodCode = value;
                _paymentMethodCodeAssigned = true;
            }
        }

        public decimal Subtotal { get; set; }
        public decimal Discount { get; set; }
        public decimal Total { get; set; }

        /// <summary>
        /// Total de impuestos trasladados en la moneda de la factura, con los impuestos locales; 0 en pagos y nómina.
        /// Solo de lectura: llega en la respuesta de CreateAsync y de GetByIdAsync; si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalTransferredTaxes { get; set; }

        /// <summary>
        /// Total de impuestos retenidos en la moneda de la factura, con los impuestos locales; 0 en pagos y nómina.
        /// Solo de lectura: llega en la respuesta de CreateAsync y de GetByIdAsync; si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalWithheldTaxes { get; set; }

        /// <summary>
        /// Parte federal de TotalTransferredTaxes (federal más local es el total). Solo de lectura: llega en GetByIdAsync
        /// con detalles; sin detalles y al crear es null. Si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalFederalTransferredTaxes { get; set; }

        /// <summary>
        /// Parte federal de TotalWithheldTaxes (federal más local es el total). Solo de lectura: llega en GetByIdAsync con
        /// detalles; sin detalles y al crear es null. Si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalFederalWithheldTaxes { get; set; }

        /// <summary>
        /// Parte local de TotalTransferredTaxes (complemento Impuestos locales). Solo de lectura: llega en GetByIdAsync
        /// con detalles; sin detalles y al crear es null. Si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalLocalTransferredTaxes { get; set; }

        /// <summary>
        /// Parte local de TotalWithheldTaxes (complemento Impuestos locales). Solo de lectura: llega en GetByIdAsync con
        /// detalles; sin detalles y al crear es null. Si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? TotalLocalWithheldTaxes { get; set; }

        /// <summary>
        /// Impuestos locales de la factura (TaxRate en porcentaje: 0.20 es 0.20 %). Solo de lectura: llega en
        /// GetByIdAsync con detalles, vacío si la factura no tiene el complemento; sin detalles y al crear es null. Para
        /// enviarlos al crear se usa Complement.LocalTaxes. Si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public List<LocalTax> LocalTaxes { get; set; }

        /// <summary>
        /// Folio fiscal (UUID) que asigna el PAC al timbrar: llega en la respuesta de CreateAsync, GetByIdAsync y
        /// GetListAsync (solo lectura en la API: al crear, el API lo ignora).
        /// </summary>
        public string Uuid { get; set; }

        public List<InvoiceResponse> Responses { get; set; }
        public Complement Complement { get; set; }
    }

    public class InvoiceIssuer : BaseDto
    {
        public string Tin { get; set; }
        public string LegalName { get; set; }
        public string TaxRegimeCode { get; set; }
        public EmployerData EmployerData { get; set; }
        public string OperationNumber { get; set; }
        public List<TaxCredential> TaxCredentials { get; set; }
    }

    public class TaxCredential
    {
        public string Base64File { get; set; }
        public FileType FileType { get; set; }
        public string Password { get; set; } // Contraseña de la llave privada: requerida en la .key; en el .cer es opcional y el API no la usa
    }

    public class InvoiceRecipient : BaseDto
    {
        public string Tin { get; set; }
        public string LegalName { get; set; }
        public string ZipCode { get; set; }
        public string CountryId { get; set; }
        public string ForeignTin { get; set; }
        public string TaxRegimeCode { get; set; }
        public string CfdiUseCode { get; set; }
        public EmployeeData EmployeeData { get; set; }
        public string Email { get; set; }
    }

    public class RelatedInvoice
    {
        public string RelationshipTypeCode { get; set; }
        public string Uuid { get; set; }
    }

    public class GlobalInformation
    {
        public string PeriodicityCode { get; set; }
        public string MonthCode { get; set; }
        public int Year { get; set; }
    }

    public class Addendum
    {
        public string Any { get; set; }
    }

    public class InvoiceItem : BaseDto
    {
        public string ItemCode { get; set; }
        public decimal Quantity { get; set; }
        public string UnitOfMeasurementCode { get; set; }
        public string Description { get; set; }
        public decimal UnitPrice { get; set; }
        public string TaxObjectCode { get; set; }

        // Nullable or optional properties
        public string ItemSku { get; set; }
        public string UnitOfMeasurement { get; set; }
        public decimal Discount { get; set; }

        /// <summary>
        /// Importe del concepto tal como se timbró, en la moneda de la factura. Solo de lectura: llega en la respuesta de
        /// CreateAsync y de GetByIdAsync; si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Amount { get; set; }

        public List<CustomsInfo> CustomsInfo { get; set; }
        public List<InvoiceItemTax> ItemTaxes { get; set; }
        public OnBehalfOf OnBehalfOf { get; set; }
        public List<PropertyInfo> PropertyInfo { get; set; }
        public List<InvoiceItemPart> Parts { get; set; }

        /// <summary>
        /// Id del ticket de Auto CFDI que este concepto factura (opcional). Solo en una factura global de ingreso (tipo I
        /// con GlobalInformation) con el emisor por referencia (Issuer.Id). Un ticket puede ir en varios conceptos, uno por
        /// grupo de objeto de impuesto e impuestos; la suma de sus conceptos debe reflejar el ticket. Si es null no se envía,
        /// aunque el serializador incluya nulos: sin TicketId la petición es la de siempre.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public string TicketId { get; set; }
    }

    public class InvoiceItemPart
    {
        public string ItemCode { get; set; }

        public string ItemSku { get; set; }

        public decimal Quantity { get; set; }

        public string UnitOfMeasurementCode { get; set; }

        public string Description { get; set; }

        public decimal UnitPrice { get; set; }

        public List<CustomsInfo> CustomsInfo { get; set; }
    }

    public class CustomsInfo
    {
        public string CustomsNumber { get; set; }
    }

    public class InvoiceItemTax
    {
        public string TaxCode { get; set; }
        public string TaxTypeCode { get; set; }
        public decimal TaxRate { get; set; }

        /// <summary>
        /// Base en las unidades de la cuota, hasta 6 decimales. Obligatoria con Cuota; con Tasa o Exento FiscalAPI la
        /// calcula. En la respuesta de CreateAsync y de GetByIdAsync es la base con la que se timbró el impuesto.
        /// </summary>
        public decimal? Base { get; set; }
        public string TaxFlagCode { get; set; }

        /// <summary>
        /// Importe del traslado o de la retención tal como se timbró, en la moneda de la factura. Solo de lectura: llega
        /// en la respuesta de CreateAsync y de GetByIdAsync; si es null no se envía.
        /// </summary>
        [JsonProperty(NullValueHandling = NullValueHandling.Ignore)]
        public decimal? Amount { get; set; }
    }

    public class OnBehalfOf
    {
        public string Tin { get; set; }
        public string LegalName { get; set; }
        public string TaxRegimeCode { get; set; }
        public string ZipCode { get; set; }
    }

    public class PropertyInfo
    {
        public string Number { get; set; }
    }

    public class InvoicePayment
    {
        [JsonIgnore] public DateTime PaymentDate { get; set; }

        [JsonProperty("PaymentDate")]
        public string InvoiceDate
        {
            get => PaymentDate.ToString(SdkConstants.SatDateFormat);
            private set => PaymentDate = DateTime.Parse(value);
        }

        public string PaymentFormCode { get; set; }
        public string CurrencyCode { get; set; }

        /// <summary>
        /// Tipo de cambio de la moneda del pago a MXN. Obligatorio con una moneda distinta de MXN; con MXN puede omitirse. El
        /// SDK no supone un valor.
        /// </summary>
        [JsonConverter(typeof(NullableDecimalJsonConverter))]
        public decimal? ExchangeRate { get; set; }

        public decimal Amount { get; set; }
        public string OperationNumber { get; set; }
        public string SourceBankTin { get; set; }
        public string SourceBankAccount { get; set; }
        public string TargetBankTin { get; set; }
        public string TargetBankAccount { get; set; }
        public string ForeignBankName { get; set; }
        public string PaymentTypeCode { get; set; }
        public string Base64PaymentCertificate { get; set; }
        public string PaymentOriginalString { get; set; }
        public string SignatureValue { get; set; }
        public List<PaidInvoice> PaidInvoices { get; set; }
    }

    public class PaidInvoice
    {
        public string Uuid { get; set; }
        public string Series { get; set; }
        public string Number { get; set; }
        public string CurrencyCode { get; set; }
        public int PartialityNumber { get; set; }
        /// <summary>Subtotal de la factura pagada.</summary>
        public decimal SubTotal { get; set; }
        public decimal PreviousBalance { get; set; }
        public decimal PaymentAmount { get; set; }
        public decimal RemainingBalance { get; set; }
        public string TaxObjectCode { get; set; }

        [JsonConverter(typeof(DecimalJsonConverter))]
        public decimal Equivalence { get; set; } = 1;

        /// <summary>El mismo valor que <see cref="SubTotal"/>, que es el que se envía.</summary>
        [Obsolete("Usa SubTotal.")]
        public decimal Subtotal
        {
            get => SubTotal;
            set => SubTotal = value;
        }

        /// <summary>Newtonsoft.Json lo consulta para no enviar el subtotal dos veces; al leer se aceptan los dos nombres.</summary>
        [EditorBrowsable(EditorBrowsableState.Never)]
        public bool ShouldSerializeSubtotal() => false;

        public decimal ExchangeRate { get; set; }
        public List<PaidInvoiceTax> PaidInvoiceTaxes { get; set; }
    }

    public class PaidInvoiceTax
    {
        public decimal Base { get; set; }
        public string TaxCode { get; set; }
        public string TaxTypeCode { get; set; }
        public decimal TaxRate { get; set; }
        public string TaxFlagCode { get; set; }
    }

    public class InvoiceResponse : BaseDto
    {
        public string InvoiceId { get; set; }
        public string InvoiceUuid { get; set; }
        public string InvoiceCertificateNumber { get; set; }
        public string InvoiceBase64Sello { get; set; }
        public DateTime InvoiceSignatureDate { get; set; }
        public string InvoiceBase64QrCode { get; set; }
        public string InvoiceBase64 { get; set; }
        public string SatBase64Sello { get; set; }
        public string SatBase64OriginalString { get; set; }
        public string SatCertificateNumber { get; set; }
    }


    public class CancelInvoiceRequest
    {
        /// <summary>
        /// Invoice id to cancel.
        /// </summary>
        public string Id { get; set; }

        /// <summary>
        /// Invoice uuid to cancel.
        /// </summary>
        public string InvoiceUuid { get; set; }

        /// <summary>
        /// Taxpayer RFC.
        /// </summary>
        [JsonProperty("tin")]
        public string Rfc { get; set; }

        /// <summary>
        /// Cancellation reason code.
        /// </summary>
        public string CancellationReasonCode { get; set; }

        /// <summary>
        /// Replacement uuid.
        /// </summary>
        public string ReplacementUuid { get; set; }

        /// <summary>
        /// Tax credentials.
        /// </summary>
        public List<TaxCredential> TaxCredentials { get; set; }
    }


    public class CancelInvoiceResponse
    {
        /// <summary>
        /// XML Acknowledgement of cancellation encoded to base 64.
        /// To retrieve the raw XML you must decode using the DecodeFromBase64() extension method.
        /// </summary>
        public string Base64CancellationAcknowledgement { get; set; }

        /// <summary>
        /// List of canceled invoice uuids. Or list of  invoice uuids in process to be canceled.
        /// </summary>
        public Dictionary<string, string> InvoiceUuids { get; set; }
    }


    public class CreatePdfRequest
    {
        public string InvoiceId { get; set; }
        public string Base64Logo { get; set; }
        public string BandColor { get; set; }
        public string FontColor { get; set; }
    }

    public class SendInvoiceRequest
    {
        public string InvoiceId { get; set; }
        public string Base64Logo { get; set; }
        public string BandColor { get; set; }
        public string FontColor { get; set; }
        public string ToEmail { get; set; }
    }

    /// <summary>
    /// Tipo de archivo de un certificado (fileType del API): 0 y 1, el CSD (sellos para timbrar y cancelar); 2 y 3, la
    /// FIEL (e.firma). El API no admite otros valores.
    /// </summary>
    public enum FileType
    {
        CertificateCsd = 0,
        PrivateKeyCsd = 1,
        CertificateFiel = 2,
        PrivateKeyFiel = 3,
    }


    /// <summary>
    /// Modelo para consultar el estado de facturas (CFDI)
    /// Permite consultar por referencias (usando id) o por valores (usando los demás campos)
    /// </summary>
    public class InvoiceStatusRequest
    {
        /// <summary>
        /// Id de la factura a consultar. Obligatorio cuando se consulta por referencias.
        /// </summary>

        public string Id { get; set; }

        /// <summary>
        /// RFC Emisor de la factura. Obligatorio cuando se consulta por valores.
        /// </summary>

        public string IssuerTin { get; set; }

        /// <summary>
        /// RFC Receptor de la factura. Obligatorio cuando se consulta por valores.
        /// </summary>

        public string RecipientTin { get; set; }

        /// <summary>
        /// Total de la factura. Obligatorio cuando se consulta por valores.
        /// </summary>

        public decimal InvoiceTotal { get; set; }

        /// <summary>
        /// Folio fiscal de la factura a consultar. Obligatorio tanto para consultas por referencias como por valores.
        /// </summary>

        public string InvoiceUuid { get; set; }

        /// <summary>
        /// Últimos ocho caracteres del sello digital del emisor. Obligatorio cuando se consulta por valores.
        /// </summary>

        public string Last8DigitsIssuerSignature { get; set; }
    }

    /// <summary>
    /// Modelo de respuesta de consulta de estado de facturas
    /// Contiene la información del estado de una factura consultada
    /// </summary>
    public class InvoiceStatusResponse
    {
        /// <summary>
        /// Código de estatus retornado por el SAT.
        /// </summary>
        public string StatusCode { get; set; }

        /// <summary>
        /// Estado actual de la factura.
        /// Posibles valores: 'Vigente' | 'Cancelado' | 'No Encontrado'
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// Indica si la factura es cancelable.
        /// Posibles valores: 'Cancelable con aceptación' | 'No cancelable' | 'Cancelable sin aceptación'
        /// </summary>
        public string CancelableStatus { get; set; }

        /// <summary>
        /// Detalle del estatus de cancelación.
        /// Posibles valores: null | 'En proceso' | 'Plazo vencido' | 'Solicitud rechazada' | 
        /// 'Cancelado sin aceptación' | 'Cancelado con aceptación'
        /// </summary>

        public string CancellationStatus { get; set; }

        /// <summary>
        /// Codigo que indica si el RFC Emisor se encuentra dentro de la lista negra de 
        /// Empresas que Facturan Operaciones Simuladas (EFOS).
        /// Posible valores: 
        /// 100: El RFC Emisor se encuentra dentro de la lista de EFOS.
        /// 200: El RFC Emisor no se encuentra dentro de la lista de EFOS.
        /// </summary>
        public string EfosValidation { get; set; }
    }

    /// <summary>
    /// Filtros de <c>Invoices.GetListAsync</c> (GET /api/v4/invoices). Cada filtro asignado se aplica y los que quedan en
    /// null no se envían; sin ninguno, la lista es la de siempre (primera página, de la más antigua a la más reciente).
    /// </summary>
    public class InvoiceListFilters
    {
        /// <summary>
        /// Primer día de la fecha de la factura (incluido), en fecha civil de México: solo cuenta la fecha (yyyy-MM-dd).
        /// Va junto con <see cref="To"/>.
        /// </summary>
        public DateTime? From { get; set; }

        /// <summary>
        /// Último día de la fecha de la factura (incluido), en fecha civil de México: solo cuenta la fecha (yyyy-MM-dd).
        /// Va junto con <see cref="From"/>.
        /// </summary>
        public DateTime? To { get; set; }

        /// <summary>RFC del emisor, exacto.</summary>
        public string IssuerTin { get; set; }

        /// <summary>RFC del receptor, exacto.</summary>
        public string RecipientTin { get; set; }

        /// <summary>Tipo de comprobante (c_TipoDeComprobante): I, E, T, P o N.</summary>
        public string TypeCode { get; set; }

        /// <summary>Estatus de la factura: B (borrador), V (vigente), C (cancelando) o X (cancelada).</summary>
        public string StatusId { get; set; }

        /// <summary>Serie, exacta.</summary>
        public string Series { get; set; }

        /// <summary>Folio, exacto.</summary>
        public string Number { get; set; }

        /// <summary>Folio fiscal (UUID).</summary>
        public string Uuid { get; set; }

        /// <summary>
        /// Orden por fecha de creación (ver <see cref="InvoiceListOrder"/>). Sin él, el API usa
        /// <see cref="InvoiceListOrder.Asc"/>.
        /// </summary>
        public string Order { get; set; }

        /// <summary>Página, desde 1. Sin ella, el API devuelve la primera.</summary>
        public int? PageNumber { get; set; }

        /// <summary>Tamaño de página (1 a 50). Sin él, el API usa 10.</summary>
        public int? PageSize { get; set; }

        /// <summary>La query string de los filtros asignados, sin el signo ?; vacía si no hay ninguno.</summary>
        internal string ToQueryString() =>
            new QueryStringBuilder()
                .AddDate("from", From)
                .AddDate("to", To)
                .Add("issuerTin", IssuerTin)
                .Add("recipientTin", RecipientTin)
                .Add("typeCode", TypeCode)
                .Add("statusId", StatusId)
                .Add("series", Series)
                .Add("number", Number)
                .Add("uuid", Uuid)
                .Add("order", Order)
                .Add("pageNumber", PageNumber)
                .Add("pageSize", PageSize)
                .ToString();
    }

    /// <summary>Valores de <see cref="InvoiceListFilters.Order"/>: el orden de la lista por fecha de creación.</summary>
    public static class InvoiceListOrder
    {
        /// <summary>De la más antigua a la más reciente (el orden por omisión).</summary>
        public const string Asc = "asc";

        /// <summary>Las más recientes primero.</summary>
        public const string Desc = "desc";
    }
}