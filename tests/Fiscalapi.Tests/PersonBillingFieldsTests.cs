using Fiscalapi.Models;
using Fiscalapi.Services;

namespace Fiscalapi.Tests;

/// <summary>
/// Esquema de cobro y plazo de pago de una persona: campos de solo lectura que llegan en la respuesta. Con el plazo
/// asignado llegan los dos campos; sin él, <c>PaymentTermId</c> y <c>PaymentTerm</c> quedan en null.
/// </summary>
public class PersonBillingFieldsTests
{
    private const string PersonId = "4b1c2d3e-0000-4000-8000-000000000003";

    private const string PersonWithPaymentTerm = """
        {"data":{"id":"4b1c2d3e-0000-4000-8000-000000000003","legalName":"Cliente de Prueba",
        "email":"client@somewhere.com","userTypeId":"C","billingSchemeId":"PayAsYouGo",
        "billingScheme":{"id":"PayAsYouGo","description":"Pago por uso",
        "createdAt":"2026-12-01T10:00:00","updatedAt":"2026-12-01T10:00:00"},
        "paymentTermId":"30","paymentTerm":{"id":"30","description":"30 días",
        "createdAt":"2026-12-01T10:00:00","updatedAt":"2026-12-01T10:00:00"}},
        "succeeded":true,"message":"","details":"","httpStatusCode":200}
        """;

    private const string PersonWithoutPaymentTerm = """
        {"data":{"id":"4b1c2d3e-0000-4000-8000-000000000003","legalName":"Cliente de Prueba",
        "email":"client@somewhere.com","userTypeId":"C","billingSchemeId":"Prepaid",
        "billingScheme":{"id":"Prepaid","description":"Prepago",
        "createdAt":"2026-12-01T10:00:00","updatedAt":"2026-12-01T10:00:00"}},
        "succeeded":true,"message":"","details":"","httpStatusCode":200}
        """;

    [Fact]
    public async Task GetById_WithPaymentTerm_DeserializesBillingSchemeAndPaymentTerm()
    {
        var api = new FakeApi();
        api.RespondWith(PersonWithPaymentTerm);
        var persons = new PersonService(api.HttpClient, FakeApi.ApiVersion);

        var person = (await persons.GetByIdAsync(PersonId)).Data;

        Assert.Equal("PayAsYouGo", person.BillingSchemeId);
        Assert.Equal("PayAsYouGo", person.BillingScheme.Id);
        Assert.Equal("Pago por uso", person.BillingScheme.Description);
        Assert.Equal("30", person.PaymentTermId);
        Assert.Equal("30", person.PaymentTerm.Id);
        Assert.Equal("30 días", person.PaymentTerm.Description);
    }

    [Fact]
    public async Task GetById_WithoutPaymentTerm_LeavesPaymentTermFieldsNull()
    {
        var api = new FakeApi();
        api.RespondWith(PersonWithoutPaymentTerm);
        var persons = new PersonService(api.HttpClient, FakeApi.ApiVersion);

        var person = (await persons.GetByIdAsync(PersonId)).Data;

        Assert.Equal("Prepaid", person.BillingSchemeId);
        Assert.Null(person.PaymentTermId);
        Assert.Null(person.PaymentTerm);
    }
}
