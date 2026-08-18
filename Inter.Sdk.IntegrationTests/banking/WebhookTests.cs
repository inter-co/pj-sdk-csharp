namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class WebhookTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public WebhookTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IncludeWebhook_SendsPutWithJsonBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/webhooks/pix-pagamento").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(204));

        _fixture.Sdk.Banking().IncludeWebhook("pix-pagamento", "https://example.com/hook");

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/webhooks/pix-pagamento");
        Assert.Equal("PUT", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("https://example.com/hook", entry.RequestMessage.Body);
        Assert.Contains("application/json",
            entry.RequestMessage.Headers!["Content-Type"].Single());
    }
}
