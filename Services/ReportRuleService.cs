using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fiscalapi.Abstractions;
using Fiscalapi.Common;
using Fiscalapi.Http;
using Fiscalapi.Models;

namespace Fiscalapi.Services
{
    public class ReportRuleService : IReportRuleService
    {
        private readonly IFiscalApiHttpClient _httpClient;
        private readonly string _apiVersion;

        public ReportRuleService(IFiscalApiHttpClient httpClient, string apiVersion)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _apiVersion = apiVersion ?? throw new ArgumentNullException(nameof(apiVersion));
        }

        private string BaseEndpoint => $"api/{_apiVersion}/reportrules";

        // Escapado para que un id con "/" o ".." no salga del recurso: Uri normaliza "../" y cambiaría la ruta.
        private string ItemEndpoint(string id) => $"{BaseEndpoint}/{Uri.EscapeDataString(id)}";

        public Task<ApiResponse<List<ReportRule>>> GetListAsync()
            => _httpClient.GetAsync<List<ReportRule>>(BaseEndpoint);

        public Task<ApiResponse<ReportRule>> GetByIdAsync(string id)
        {
            ValidateId(id);
            return _httpClient.GetAsync<ReportRule>(ItemEndpoint(id));
        }

        public Task<ApiResponse<string>> CreateAsync(ReportRule reportRule)
        {
            if (reportRule == null)
                throw new ArgumentNullException(nameof(reportRule), "No se acepta una regla de reporte nula");

            return _httpClient.PostAsync<string>(BaseEndpoint, reportRule);
        }

        /// <summary>
        /// El cuerpo lleva el id de la ruta: el API rechaza la petición si no coinciden, así que se asigna aquí
        /// para que el id no pueda diferir.
        /// </summary>
        public Task<ApiResponse<bool>> UpdateAsync(string id, ReportRule reportRule)
        {
            ValidateId(id);
            if (reportRule == null)
                throw new ArgumentNullException(nameof(reportRule), "No se acepta una regla de reporte nula");

            reportRule.Id = id;
            return _httpClient.PutAsync<bool>(ItemEndpoint(id), reportRule);
        }

        public Task<ApiResponse<bool>> DeleteAsync(string id)
        {
            ValidateId(id);
            return _httpClient.DeleteAsync(ItemEndpoint(id));
        }

        // Sin id, la ruta sería la de la lista (GET) o la colección (DELETE): se rechaza antes de llamar al API.
        private static void ValidateId(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("Se requiere el id de la regla de reporte", nameof(id));
        }
    }
}
