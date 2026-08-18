namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BalanceTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BalanceTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void RetrieveBalance_SendsAuthAndSdkHeaders_AndDeserializesBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/saldo").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    disponivel = 1500.75,
                    bloqueadoCheque = 10.50,
                    bloqueadoJudicialmente = 0,
                    bloqueadoAdministrativo = 0,
                    limite = 5000
                }));

        Balance balance = _fixture.Sdk.Banking().RetrieveBalance("2026-08-17");

        Assert.Equal(1500.75m, balance.Available);
        Assert.Equal(10.50m, balance.CheckBlocked);
        Assert.Equal(5000m, balance.Limit);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/saldo");
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
        Assert.Equal("csharp",
            entry.RequestMessage.Headers!["x-inter-sdk"].Single());
        Assert.Equal("2026-08-17",
            entry.RequestMessage.Query!["dataSaldo"].Single());
    }
}
