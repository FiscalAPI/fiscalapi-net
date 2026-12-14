using Fiscalapi.Models;
using Fiscalapi.Services;

namespace Fiscalapi.Tests;

/// <summary>
/// Llave de idempotencia de Manifests.SignAsync: si se pasa una, la petición lleva el header Idempotency-Key con ese valor
/// y el cuerpo no cambia; sin llave de idempotencia, el header no se envía.
/// </summary>
public class ManifestServiceIdempotencyKeyTests
{
    private const string IdempotencyKey = "manifest-01-0001";

    private const string SignedResponse =
        """{"data":{"base64File":"PD94bWwgdmVyc2lvbj0iMS4wIj8+","fileName":"manifiesto","fileExtension":".pdf"},"succeeded":true,"message":"","details":"","httpStatusCode":200}""";

    private readonly FakeApi _api = new();

    private ManifestService Manifests => new(_api.HttpClient, FakeApi.ApiVersion);

    private static SignManifestRequest NewSignature() => new()
    {
        Base64Cer = "Q0VSVElGSUNBRE8=",
        Base64Key = "TExBVkU=",
        Password = "12345678a"
    };

    [Fact]
    public async Task SignAsync_WithAKey_SendsTheIdempotencyKeyHeader()
    {
        _api.RespondWith(SignedResponse);

        await Manifests.SignAsync(NewSignature(), IdempotencyKey);

        var request = Assert.Single(_api.Requests);
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal(new Uri(FakeApi.BaseAddress, "api/v4/manifests"), request.Uri);
        Assert.Equal(IdempotencyKey, request.Headers["Idempotency-Key"]);
        Assert.DoesNotContain(IdempotencyKey, request.Body!);
    }

    [Fact]
    public async Task SignAsync_WithoutAKey_DoesNotSendTheIdempotencyKeyHeader()
    {
        _api.RespondWith(SignedResponse);

        await Manifests.SignAsync(NewSignature());

        var request = Assert.Single(_api.Requests);
        Assert.Equal(new Uri(FakeApi.BaseAddress, "api/v4/manifests"), request.Uri);
        Assert.False(request.Headers.ContainsKey("Idempotency-Key"));
    }

    [Fact]
    public async Task SignAsync_WithAndWithoutAKey_SendsTheSameBody()
    {
        _api.RespondWith(SignedResponse);

        await Manifests.SignAsync(NewSignature());
        await Manifests.SignAsync(NewSignature(), IdempotencyKey);

        Assert.Equal(2, _api.Requests.Count);
        Assert.Equal(_api.Requests[0].Body, _api.Requests[1].Body);
    }
}
