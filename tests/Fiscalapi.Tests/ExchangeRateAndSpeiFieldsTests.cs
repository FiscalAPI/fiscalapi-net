using Fiscalapi.Models;
using Fiscalapi.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Fiscalapi.Tests;

/// <summary>
/// El SDK no supone el tipo de cambio: sin asignarlo no viaja (con MXN y XXX el API lo acepta omitido) y asignado viaja
/// tal cual, en la factura y en el complemento de pago. Los datos del comprobante SPEI viajan solo si se asignan. Los
/// mismos escenarios viven en los SDK de Node.js, Python, PHP y Java.
/// </summary>
public class ExchangeRateAndSpeiFieldsTests
{
    private static readonly string[] SpeiKeys =
        ["paymentTypeCode", "base64PaymentCertificate", "paymentOriginalString", "signatureValue"];

    private readonly FakeApi _api = new();

    private static Invoice PaymentInvoice(InvoicePayment payment) =>
        new() { TypeCode = "P", CurrencyCode = "XXX", Complement = new Complement { Payment = payment } };

    private async Task<JObject> SendAsync(Invoice invoice)
    {
        await new InvoiceService(_api.HttpClient, FakeApi.ApiVersion).CreateAsync(invoice);
        var body = Assert.Single(_api.Requests).Body!;
        return JObject.Load(new JsonTextReader(new StringReader(body)) { FloatParseHandling = FloatParseHandling.Decimal });
    }

    [Theory]
    [InlineData("MXN")]
    [InlineData("USD")]
    public async Task Invoice_WithoutExchangeRate_DoesNotSendIt(string currencyCode)
    {
        var sent = await SendAsync(new Invoice { CurrencyCode = currencyCode });

        Assert.False(sent.ContainsKey("exchangeRate"));
    }

    [Fact]
    public async Task Invoice_WithExchangeRate_SendsItAsIs()
    {
        var sent = await SendAsync(new Invoice { CurrencyCode = "USD", ExchangeRate = 19.9072m });

        Assert.Equal(19.9072m, sent.Value<decimal>("exchangeRate"));
    }

    [Fact]
    public async Task Payment_WithoutOptionalFields_DoesNotSendThem()
    {
        var sent = await SendAsync(PaymentInvoice(new InvoicePayment { CurrencyCode = "MXN" }));

        var payment = (JObject)sent["complement"]!["payment"]!;
        Assert.False(payment.ContainsKey("exchangeRate"));
        Assert.All(SpeiKeys, key => Assert.False(payment.ContainsKey(key)));
    }

    [Fact]
    public async Task Payment_WithExchangeRate_SendsItWithoutTrailingDecimals()
    {
        await new InvoiceService(_api.HttpClient, FakeApi.ApiVersion)
            .CreateAsync(PaymentInvoice(new InvoicePayment { CurrencyCode = "MXN", ExchangeRate = 1.0m }));

        Assert.Contains("\"currencyCode\":\"MXN\",\"exchangeRate\":1,", Assert.Single(_api.Requests).Body);
    }

    [Fact]
    public async Task Payment_WithSpeiFields_SendsThemAsIs()
    {
        var sent = await SendAsync(PaymentInvoice(new InvoicePayment
        {
            CurrencyCode = "MXN",
            PaymentTypeCode = "01",
            Base64PaymentCertificate = "Y2VydGlmaWNhZG8=",
            PaymentOriginalString = "||1|28122026|28122026|",
            SignatureValue = "c2VsbG8=",
        }));

        var payment = sent["complement"]!["payment"]!;
        Assert.Equal(
            ["01", "Y2VydGlmaWNhZG8=", "||1|28122026|28122026|", "c2VsbG8="],
            SpeiKeys.Select(key => payment.Value<string>(key)));
    }

    [Theory]
    [InlineData("""{"exchangeRate":null}""", null)]
    [InlineData("""{"exchangeRate":19.9072}""", "19.9072")]
    public void Response_ExchangeRate_IsReadAsReceived(string json, string? expected)
    {
        decimal? expectedRate = expected is null ? null : decimal.Parse(expected, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Equal(expectedRate, JsonConvert.DeserializeObject<Invoice>(json)!.ExchangeRate);
    }
}
