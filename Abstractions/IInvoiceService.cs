using System.Threading.Tasks;
using Fiscalapi.Common;
using Fiscalapi.Models;

namespace Fiscalapi.Abstractions
{
    /// <summary>
    /// Interface for the Invoice service
    /// </summary>
    public interface IInvoiceService : IFiscalApiService<Invoice>
    {
        /// <summary>
        /// Lista las facturas del tenant con los filtros y el orden asignados (null o sin filtros: la lista de siempre,
        /// primera página). GET /api/v4/invoices
        /// </summary>
        Task<ApiResponse<PagedList<Invoice>>> GetListAsync(InvoiceListFilters filters);

        /// <summary>
        /// Crea una factura. POST /api/v4/invoices
        /// Con <paramref name="idempotencyKey"/> (de 1 a 64 caracteres ASCII visibles, sin espacios) se envía el header
        /// Idempotency-Key: repetir la misma llave de idempotencia con la misma petición, dentro de 24 h, devuelve la factura original con el
        /// header Idempotent-Replayed: true y sin timbrar otra vez; con otra petición, 422; con la original aún en proceso, 409.
        /// Sin ella, el header no se envía.
        /// Si un 500 dice que no se recibió a tiempo la confirmación del timbrado, repite la misma petición con la
        /// misma llave cada minuto: responde 409 durante la verificación y después la factura, o la emite de nuevo si
        /// no se timbró. No uses una llave nueva.
        /// Un 422 también llega cuando el emisor va por id y la llave privada (.key) de su CSD guardado no tiene su
        /// contraseña; hay que volver a cargar el certificado (.cer) y la llave privada (.key) con su contraseña y, si
        /// enviaste una llave de idempotencia, reintentar con una nueva.
        /// </summary>
        Task<ApiResponse<Invoice>> CreateAsync(Invoice requestModel, string idempotencyKey = null);

        /// <summary>
        /// Cancela una factura de cualquier tipo. Al cancelar por referencias (con id), un 422 también llega cuando la
        /// llave privada (.key) del CSD guardado del emisor no tiene su contraseña; hay que volver a cargar el
        /// certificado (.cer) y la llave privada (.key) con su contraseña.
        /// </summary>
        Task<ApiResponse<CancelInvoiceResponse>> CancelAsync(CancelInvoiceRequest requestModel);

        // Get invoice PDF file
        Task<ApiResponse<FileResponse>> GetPdfAsync(CreatePdfRequest requestModel);

        // Get invoice XML file
        Task<ApiResponse<FileResponse>> GetXmlAsync(string id);

        // Send invoice to the email
        Task<ApiResponse<bool>> SendAsync(SendInvoiceRequest requestModel);


        // Get invoice status
        Task<ApiResponse<InvoiceStatusResponse>> GetStatusAsync(InvoiceStatusRequest requestModel);
    }
}