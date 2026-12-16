using Fiscalapi.Common;

namespace Fiscalapi.Models
{
    /// <summary>
    /// Regla de reporte: el logo y los colores del PDF de los CFDI del tenant. Con <see cref="Tin"/> aplica al emisor
    /// con ese RFC; sin RFC, es la regla general del tenant.
    /// </summary>
    public class ReportRule : BaseDto
    {
        public string Tin { get; set; }
        public string BandColor { get; set; }
        public string FontColor { get; set; }
        public string Base64Logo { get; set; }
        public string IncomeReportId { get; set; }
        public string CreditNoteReportId { get; set; }
        public string PaymentReportId { get; set; }
        public string PayrollReportId { get; set; }
        public string TransportationReportId { get; set; }
    }
}
