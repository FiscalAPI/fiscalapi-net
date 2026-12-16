using System.Collections.Generic;
using System.Threading.Tasks;
using Fiscalapi.Common;
using Fiscalapi.Models;

namespace Fiscalapi.Abstractions
{
    /// <summary>
    /// Servicio de solo lectura de los reportes disponibles para las reglas de reporte.
    /// </summary>
    public interface IReportService
    {
        /// <summary>Lista los reportes del sistema y los personalizados del tenant, sin paginar. GET /api/v4/reports</summary>
        Task<ApiResponse<List<Report>>> GetListAsync();
    }
}
