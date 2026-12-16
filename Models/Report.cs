using Fiscalapi.Common;

namespace Fiscalapi.Models
{
    /// <summary>
    /// Reporte que una regla de reporte puede usar en sus campos *ReportId.
    /// </summary>
    public class Report : BaseDto
    {
        public string Description { get; set; }

        /// <summary>System: reporte del sistema. Custom: reporte personalizado del tenant.</summary>
        public string Category { get; set; }
    }
}
