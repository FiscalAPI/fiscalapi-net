using Fiscalapi.Models;
using Fiscalapi.Models.ForeignTrade;
using Fiscalapi.Services;
using Newtonsoft.Json.Linq;

namespace Fiscalapi.Tests;

/// <summary>
/// Los días pagados de la nómina y el valor en dólares de una mercancía son obligatorios al timbrar: si faltan, no viajan
/// como 0, para que el API responda la falla del campo. Un 0 asignado sí viaja.
/// </summary>
public class OmittedComplementAmountsTests
{
    private readonly FakeApi _api = new();

    private async Task<JObject> SendAsync(Complement complement)
    {
        await new InvoiceService(_api.HttpClient, FakeApi.ApiVersion).CreateAsync(new Invoice { Complement = complement });
        return (JObject)JObject.Parse(Assert.Single(_api.Requests).Body!)["complement"]!;
    }

    private async Task<JObject> SendPayrollAsync(Payroll payroll) =>
        (JObject)(await SendAsync(new Complement { Payroll = payroll }))["payroll"]!;

    private async Task<JObject> SendMercanciaAsync(Mercancia mercancia)
    {
        var sent = await SendAsync(new Complement { ComercioExterior = new ComercioExterior { Mercancias = [mercancia] } });
        return (JObject)sent["comercioExterior"]!["mercancias"]![0]!;
    }

    [Fact]
    public async Task Payroll_WithoutDaysPaid_DoesNotSendIt()
    {
        var payroll = await SendPayrollAsync(new Payroll { PayrollTypeCode = "O" });

        Assert.False(payroll.ContainsKey("daysPaid"));
    }

    [Fact]
    public async Task Payroll_WithZeroDaysPaid_SendsZero()
    {
        var payroll = await SendPayrollAsync(new Payroll { DaysPaid = 0m });

        Assert.Equal(0m, payroll.Value<decimal?>("daysPaid"));
    }

    [Fact]
    public async Task Mercancia_WithoutValorDolares_DoesNotSendIt()
    {
        var mercancia = await SendMercanciaAsync(new Mercancia { NoIdentificacion = "SKU-1" });

        Assert.False(mercancia.ContainsKey("valorDolares"));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("20.0912")]
    public async Task Mercancia_WithValorDolares_SendsItAsIs(string value)
    {
        var expected = decimal.Parse(value, System.Globalization.CultureInfo.InvariantCulture);

        var mercancia = await SendMercanciaAsync(new Mercancia { ValorDolares = expected });

        Assert.Equal(expected, mercancia.Value<decimal?>("valorDolares"));
    }
}
