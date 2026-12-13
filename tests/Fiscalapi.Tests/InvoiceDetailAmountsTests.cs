using Fiscalapi.Http;
using Fiscalapi.Models;
using Fiscalapi.Services;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;

namespace Fiscalapi.Tests;

/// <summary>
/// Importes de solo lectura de la factura: GET /api/v4/invoices/{id}?details=true trae el importe de cada concepto, la base
/// y el importe de cada impuesto, los totales de traslados y retenciones (federales y locales) y los impuestos locales.
/// La fixture invoice-detail-amounts.json es la respuesta real del back local, la misma en los 5 SDK. Al crear una
/// factura, esos campos sin asignar no viajan en el cuerpo, aunque el serializador incluya nulos.
/// </summary>
public class InvoiceDetailAmountsTests
{
    private const string InvoiceId = "6f24aa46-32cc-4a1b-ad07-3e49be8609f8";

    private static readonly string[] ReadOnlyAmountProperties =
    {
        "amount", "totalTransferredTaxes", "totalWithheldTaxes", "totalFederalTransferredTaxes",
        "totalFederalWithheldTaxes", "totalLocalTransferredTaxes", "totalLocalWithheldTaxes", "localTaxes"
    };

    private readonly FakeApi _api = new();

    private InvoiceService Invoices => new(_api.HttpClient, FakeApi.ApiVersion);

    private async Task<Invoice> GetInvoiceWithDetails()
    {
        _api.RespondWith(FakeApi.ReadFixture("invoice-detail-amounts.json"));

        var response = await Invoices.GetByIdAsync(InvoiceId, true);

        Assert.True(response.Succeeded);
        Assert.Equal(
            new Uri(FakeApi.BaseAddress, $"api/v4/invoices/{InvoiceId}?details=true"),
            Assert.Single(_api.Requests).Uri);
        return response.Data;
    }

    [Fact]
    public async Task GetByIdWithDetails_ReadsTheInvoiceTotals()
    {
        var invoice = await GetInvoiceWithDetails();

        Assert.Equal(6893.320000m, invoice.TotalTransferredTaxes);
        Assert.Equal(822.470000m, invoice.TotalWithheldTaxes);
        Assert.Equal(6893.320000m, invoice.TotalFederalTransferredTaxes);
        Assert.Equal(800.470000m, invoice.TotalFederalWithheldTaxes);
        Assert.Equal(0.00m, invoice.TotalLocalTransferredTaxes);
        Assert.Equal(22.00m, invoice.TotalLocalWithheldTaxes);
        Assert.Equal("3f1c2a7e-5b4d-4e6f-9a8b-0c1d2e3f4a5b", invoice.TenantId);
    }

    [Fact]
    public async Task GetByIdWithDetails_ReadsTheLocalTaxes()
    {
        var invoice = await GetInvoiceWithDetails();

        Assert.Equal(
            new[] { ("CEDULAR", 3.00m, 6.00m, "R"), ("ISH", 8.00m, 16.00m, "R") },
            invoice.LocalTaxes.Select(t => (t.TaxName, t.TaxRate, t.TaxAmount, t.TaxFlagCode)));
    }

    [Fact]
    public async Task GetByIdWithDetails_ReadsTheItemAmountsAndTheBaseAndAmountOfEachTax()
    {
        var invoice = await GetInvoiceWithDetails();

        Assert.Equal(
            new decimal?[] { 34083.625000m, 2006.800000m, 7504.500000m },
            invoice.Items.Select(i => i.Amount));
        Assert.Equal(
            new[]
            {
                (33827.775000m, "002", 0.160000m, "T", 5412.444000m),
                (1750.950000m, "002", 0.160000m, "T", 280.152000m),
                (7504.500000m, "002", 0.160000m, "T", 1200.720000m),
                (7504.500000m, "002", 0.106666m, "R", 800.474997m),
            },
            invoice.Items.SelectMany(i => i.ItemTaxes)
                .Select(t => (t.Base!.Value, t.TaxCode, t.TaxRate, t.TaxFlagCode, t.Amount!.Value)));
    }

    [Fact]
    public async Task CreateAsync_DoesNotSendTheReadOnlyAmounts_EvenWithSettingsThatIncludeNulls()
    {
        var settings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Include,
        };
        var httpClient = new FiscalApiHttpClient(new HttpClient(_api) { BaseAddress = FakeApi.BaseAddress }, settings);

        await new InvoiceService(httpClient, FakeApi.ApiVersion).CreateAsync(NewIncomeInvoice());

        var body = Assert.Single(_api.Requests).Body!;
        Assert.Contains("\"pacConfirmation\":null", body);
        Assert.All(ReadOnlyAmountProperties, property => Assert.DoesNotContain($"\"{property}\"", body));
    }

    private static Invoice NewIncomeInvoice() => new()
    {
        Series = "F",
        Number = "1001",
        Date = new DateTime(2026, 12, 13, 10, 0, 0),
        PaymentFormCode = "01",
        ExpeditionZipCode = "42501",
        Issuer = new InvoiceIssuer { Id = "4b1c2d3e-0000-4000-8000-000000000002" },
        Recipient = new InvoiceRecipient { Id = "4b1c2d3e-0000-4000-8000-000000000003" },
        Items = new List<InvoiceItem>
        {
            new()
            {
                ItemCode = "01010101",
                Quantity = 1,
                UnitOfMeasurementCode = "E48",
                Description = "Servicio",
                UnitPrice = 100.00m,
                TaxObjectCode = "02",
                ItemTaxes = new List<InvoiceItemTax>
                {
                    new() { TaxCode = "002", TaxTypeCode = "Tasa", TaxRate = 0.160000m, TaxFlagCode = "T" },
                },
            },
        },
    };
}
