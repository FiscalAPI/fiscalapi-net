using Fiscalapi.Models;
using Fiscalapi.Services;
using Newtonsoft.Json.Linq;

namespace Fiscalapi.Tests;

/// <summary>
/// El porcentaje de tiempo del empleado y el recurso propio del patrón son opcionales: si faltan, no viajan como 0, que el
/// API rechaza (el porcentaje va de 0.001 a 100 y el recurso propio exige su origen).
/// </summary>
public class OmittedEmploymentAmountsTests
{
    private readonly FakeApi _api = new();

    private JObject Sent() => JObject.Parse(Assert.Single(_api.Requests).Body!);

    [Theory]
    [InlineData(null)]
    [InlineData("50.5")]
    public async Task EmployeeData_SendsTimePercentageOnlyWhenAssigned(string? value)
    {
        var expected = Parse(value);
        var data = new EmployeeData { EmployeePersonId = "empleado", EmployerPersonId = "patron" };
        if (expected is not null) data.TimePercentage = expected.Value;

        await new EmployeeService(_api.HttpClient, FakeApi.ApiVersion).CreateAsync(data);

        AssertSent("timePercentage", expected);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("0")]
    [InlineData("1500.25")]
    public async Task EmployerData_SendsOwnResourceAmountOnlyWhenAssigned(string? value)
    {
        var expected = Parse(value);
        var data = new EmployerData { PersonId = "patron" };
        if (expected is not null) data.OwnResourceAmount = expected.Value;

        await new EmployerService(_api.HttpClient, FakeApi.ApiVersion).UpdateAsync(data);

        AssertSent("ownResourceAmount", expected);
    }

    private static decimal? Parse(string? value) =>
        value is null ? null : decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

    private void AssertSent(string property, decimal? expected)
    {
        var sent = Sent();

        Assert.Equal(expected is not null, sent.ContainsKey(property));
        Assert.Equal(expected, sent.Value<decimal?>(property));
    }
}
