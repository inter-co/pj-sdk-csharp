namespace Inter.Sdk.IntegrationTests;

using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class ErrorHandlingTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public ErrorHandlingTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void RetrieveBalance_On4xx_ThrowsSdkExceptionWithParsedError()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/saldo").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(404)
                .WithBodyAsJson(new
                {
                    title = "Não encontrado",
                    detail = "Saldo indisponível para a data"
                }));

        SdkException ex = Assert.Throws<SdkException>(
            () => _fixture.Sdk.Banking().RetrieveBalance(null));

        Assert.Equal("Não encontrado", ex.Error.Title);
        Assert.Equal("Saldo indisponível para a data", ex.Error.Detail);
    }
}
