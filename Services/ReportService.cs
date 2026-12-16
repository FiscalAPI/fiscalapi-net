using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Fiscalapi.Abstractions;
using Fiscalapi.Common;
using Fiscalapi.Http;
using Fiscalapi.Models;

namespace Fiscalapi.Services
{
    public class ReportService : IReportService
    {
        private readonly IFiscalApiHttpClient _httpClient;
        private readonly string _apiVersion;

        public ReportService(IFiscalApiHttpClient httpClient, string apiVersion)
        {
            _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
            _apiVersion = apiVersion ?? throw new ArgumentNullException(nameof(apiVersion));
        }

        public Task<ApiResponse<List<Report>>> GetListAsync()
            => _httpClient.GetAsync<List<Report>>($"api/{_apiVersion}/reports");
    }
}
