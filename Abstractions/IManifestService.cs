using Fiscalapi.Common;
using Fiscalapi.Models;
using System.Threading.Tasks;

namespace Fiscalapi.Abstractions
{
    public interface IManifestService
    {
        Task<ApiResponse<FileResponse>> SignAsync(SignManifestRequest requestModel);

        /// <summary>
        /// Firma la carta manifiesto con la FIEL. POST /api/v4/manifests
        /// Con <paramref name="idempotencyKey"/> (de 1 a 64 caracteres ASCII visibles, sin espacios) se envía el header
        /// Idempotency-Key: repetir la misma llave de idempotencia con la misma petición, dentro de 24 h, devuelve la
        /// respuesta original con el header Idempotent-Replayed: true y sin firmar otra vez, también si fue un 404, un 409
        /// o un 502; con otra petición, 422; con la original aún en proceso, 409. Para reenviar después de un error, usa
        /// una llave nueva. Sin ella, el header no se envía.
        /// </summary>
        Task<ApiResponse<FileResponse>> SignAsync(SignManifestRequest requestModel, string idempotencyKey);
    }
}
