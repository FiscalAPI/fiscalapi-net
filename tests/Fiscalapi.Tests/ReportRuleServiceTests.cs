using System;
using System.Threading.Tasks;
using Fiscalapi.Common;
using Fiscalapi.Models;
using Fiscalapi.Services;

namespace Fiscalapi.Tests;

/// <summary>
/// Reglas de reporte (/api/v4/reportrules) y reportes (/api/v4/reports): rutas, métodos, cuerpo y respuestas del API.
/// </summary>
public class ReportRuleServiceTests
{
    private const string RuleId = "9d2f6c1e-3b4a-4f5e-8c7d-1a2b3c4d5e6f";

    private readonly FakeApi _api = new();

    private ReportRuleService Rules => new(_api.HttpClient, FakeApi.ApiVersion);

    private static ReportRule NewRule() => new()
    {
        Tin = "EKU9003173C9",
        BandColor = "#E01B84",
        FontColor = "#FFFFFF",
        Base64Logo = "iVBORw0KGgo=",
        IncomeReportId = "11111111-1111-4111-8111-111111111111"
    };

    [Fact]
    public async Task GetListAsync_SendsGetToTheRulesPathWithoutPagination()
    {
        _api.RespondWith($"{{\"data\":[{{\"id\":\"{RuleId}\",\"tin\":\"EKU9003173C9\"}}],\"succeeded\":true}}");

        await Rules.GetListAsync();

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, "api/v4/reportrules"), request.Uri);
        Assert.Null(request.Body);
    }

    [Fact]
    public async Task GetListAsync_DeserializesTheRules()
    {
        _api.RespondWith($"{{\"data\":[{{\"id\":\"{RuleId}\",\"tin\":\"EKU9003173C9\",\"bandColor\":\"#E01B84\"," +
            "\"fontColor\":\"#FFFFFF\",\"incomeReportId\":\"11111111-1111-4111-8111-111111111111\"," +
            "\"tenantId\":\"102e5f13-e114-41dd-bea7-507fce177281\"}],\"succeeded\":true}");

        var response = await Rules.GetListAsync();

        var rule = Assert.Single(response.Data);
        Assert.Equal(RuleId, rule.Id);
        Assert.Equal("EKU9003173C9", rule.Tin);
        Assert.Equal("#E01B84", rule.BandColor);
        Assert.Equal("#FFFFFF", rule.FontColor);
        Assert.Equal("11111111-1111-4111-8111-111111111111", rule.IncomeReportId);
        Assert.Equal("102e5f13-e114-41dd-bea7-507fce177281", rule.TenantId);
    }

    [Fact]
    public async Task GetByIdAsync_SendsGetWithTheIdAndNoDetailsParameter()
    {
        _api.RespondWith($"{{\"data\":{{\"id\":\"{RuleId}\",\"tin\":null}},\"succeeded\":true}}");

        var response = await Rules.GetByIdAsync(RuleId);

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, $"api/v4/reportrules/{RuleId}"), request.Uri);
        Assert.Equal(RuleId, response.Data.Id);
        Assert.Null(response.Data.Tin);
    }

    [Fact]
    public async Task CreateAsync_PostsTheRuleAndReturnsTheNewId()
    {
        _api.RespondWith($"{{\"data\":\"{RuleId}\",\"succeeded\":true}}");

        var response = await Rules.CreateAsync(NewRule());

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, "api/v4/reportrules"), request.Uri);
        var body = Newtonsoft.Json.Linq.JObject.Parse(request.Body!);
        Assert.Equal("EKU9003173C9", body.Value<string>("tin"));
        Assert.Equal("#E01B84", body.Value<string>("bandColor"));
        Assert.Equal(RuleId, response.Data);
    }

    [Fact]
    public async Task UpdateAsync_PutsTheRuleWithTheRouteIdInTheBody()
    {
        _api.RespondWith("{\"data\":true,\"succeeded\":true}");

        var response = await Rules.UpdateAsync(RuleId, NewRule());

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Put, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, $"api/v4/reportrules/{RuleId}"), request.Uri);
        Assert.Equal(RuleId, Newtonsoft.Json.Linq.JObject.Parse(request.Body!).Value<string>("id"));
        Assert.True(response.Data);
    }

    [Fact]
    public async Task DeleteAsync_SendsDeleteWithTheId()
    {
        _api.RespondWith("{\"data\":true,\"succeeded\":true}");

        var response = await Rules.DeleteAsync(RuleId);

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Delete, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, $"api/v4/reportrules/{RuleId}"), request.Uri);
        Assert.True(response.Data);
    }

    [Fact]
    public async Task IdBasedOperations_EscapeTheIdSoItCannotLeaveTheRulesPath()
    {
        const string escapedPath = "/api/v4/reportrules/..%2Fapikeys%2Fabc";
        _api.RespondWith($"{{\"data\":{{\"id\":\"{RuleId}\"}},\"succeeded\":true}}");
        await Rules.GetByIdAsync("../apikeys/abc");
        _api.RespondWith("{\"data\":true,\"succeeded\":true}");
        await Rules.DeleteAsync("../apikeys/abc");

        Assert.Equal(2, _api.Requests.Count);
        Assert.All(_api.Requests, request => Assert.Equal(escapedPath, request.Uri.AbsolutePath));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public async Task IdBasedOperations_RejectAnEmptyIdBeforeCallingTheApi(string id)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Rules.GetByIdAsync(id));
        await Assert.ThrowsAsync<ArgumentException>(() => Rules.UpdateAsync(id, NewRule()));
        await Assert.ThrowsAsync<ArgumentException>(() => Rules.DeleteAsync(id));
        Assert.Empty(_api.Requests);
    }

    [Fact]
    public async Task ReportService_ListsReportsWithoutPagination()
    {
        _api.RespondWith("{\"data\":[{\"id\":\"11111111-1111-4111-8111-111111111111\",\"description\":\"Ingreso\",\"category\":\"System\"}],\"succeeded\":true}");

        var response = await new ReportService(_api.HttpClient, FakeApi.ApiVersion).GetListAsync();

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, "api/v4/reports"), request.Uri);
        var report = Assert.Single(response.Data);
        Assert.Equal(("Ingreso", "System"), (report.Description, report.Category));
    }

    [Fact]
    public void Client_ExposesTheReportRuleAndReportServices()
    {
        var client = FiscalApiClient.Create(new FiscalapiSettings
        {
            ApiUrl = FakeApi.BaseAddress.ToString(),
            ApiKey = "sk_test_sdk",
            ApiVersion = FakeApi.ApiVersion,
            Tenant = "tenant"
        });

        Assert.IsType<ReportRuleService>(client.ReportRules);
        Assert.IsType<ReportService>(client.Reports);
    }
}
