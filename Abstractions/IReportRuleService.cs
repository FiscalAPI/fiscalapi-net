using System.Collections.Generic;
using System.Threading.Tasks;
using Fiscalapi.Common;
using Fiscalapi.Models;

namespace Fiscalapi.Abstractions
{
    /// <summary>
    /// Servicio de reglas de reporte (logo y colores del PDF de los CFDI).
    /// </summary>
    public interface IReportRuleService
    {
        /// <summary>Lista todas las reglas de reporte del tenant, sin paginar. GET /api/v4/reportrules</summary>
        Task<ApiResponse<List<ReportRule>>> GetListAsync();

        /// <summary>Obtiene una regla de reporte por su id. GET /api/v4/reportrules/{id}</summary>
        Task<ApiResponse<ReportRule>> GetByIdAsync(string id);

        /// <summary>Crea una regla de reporte y responde su id en <see cref="ApiResponse{T}.Data"/>. POST /api/v4/reportrules</summary>
        Task<ApiResponse<string>> CreateAsync(ReportRule reportRule);

        /// <summary>Reemplaza la regla por completo; responde true si se guardó. PUT /api/v4/reportrules/{id}</summary>
        Task<ApiResponse<bool>> UpdateAsync(string id, ReportRule reportRule);

        /// <summary>Elimina una regla de reporte de forma definitiva. DELETE /api/v4/reportrules/{id}</summary>
        Task<ApiResponse<bool>> DeleteAsync(string id);
    }
}
