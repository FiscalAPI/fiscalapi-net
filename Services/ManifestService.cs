using Fiscalapi.Abstractions;
using Fiscalapi.Common;
using Fiscalapi.Http;
using Fiscalapi.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Fiscalapi.Services
{
    public class ManifestService : IManifestService
    {
        private const string IdempotencyKeyHeader = "Idempotency-Key";

        private readonly IFiscalApiHttpClient _httpClient;
        private readonly string _apiVersion;

        public ManifestService(IFiscalApiHttpClient httpClient, string apiVersion)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _apiVersion = apiVersion ?? throw new ArgumentNullException(nameof(apiVersion));
        }

        public Task<ApiResponse<FileResponse>> SignAsync(SignManifestRequest requestModel)
            => SignAsync(requestModel, null);

        public async Task<ApiResponse<FileResponse>> SignAsync(SignManifestRequest requestModel, string idempotencyKey)
        {
            if (requestModel == null)
                throw new ArgumentNullException(nameof(requestModel));

            var endpoint = $"api/{_apiVersion}/manifests";
            if (idempotencyKey == null)
                return await _httpClient.PostAsync<FileResponse>(endpoint, requestModel);

            var headers = new Dictionary<string, string> { [IdempotencyKeyHeader] = idempotencyKey };
            return await _httpClient.PostAsync<FileResponse>(endpoint, requestModel, headers);
        }
    }
}
