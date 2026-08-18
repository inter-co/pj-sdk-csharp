namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BankingWebhookCallbackTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BankingWebhookCallbackTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void RetrieveWebhook_SendsGet_AndDeserializesBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/webhooks/pix-pagamento").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    webhookUrl = "https://example.com/hook",
                    criacao = "2026-08-17T10:00:00Z"
                }));

        Webhook webhook = _fixture.Sdk.Banking().RetrieveWebhook("pix-pagamento");

        Assert.Equal("https://example.com/hook", webhook.WebhookUrl);
        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/webhooks/pix-pagamento");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
    }

    [Fact]
    public void DeleteWebhook_SendsDelete()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/webhooks/pix-pagamento").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        _fixture.Sdk.Banking().DeleteWebhook("pix-pagamento");

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/webhooks/pix-pagamento");
        Assert.Equal("DELETE", entry.RequestMessage.Method.ToUpperInvariant());
    }

    [Fact]
    public void RetrieveCallbacksPage_SendsQueryParams_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/webhooks/pix-pagamento/callbacks").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 1,
                    totalElementos = 1,
                    ultimaPagina = true,
                    primeiraPagina = true,
                    tamanhoPagina = 50,
                    numeroDeElementos = 1,
                    data = new[]
                    {
                        new { webhookUrl = "https://example.com/hook", numeroTentativa = 1, dataEnvio = "2026-08-17T10:00:00Z" }
                    }
                }));

        CallbackPage page = _fixture.Sdk.Banking().RetrieveCallbacksPage(
            "pix-pagamento", "2026-08-01", "2026-08-17", null, 0, 50);

        Assert.Equal(1, page.TotalPages);
        var callback = Assert.Single(page.Data);
        Assert.Equal("https://example.com/hook", callback.WebhookUrl);
        Assert.Equal(1, callback.AttemptNumber);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/webhooks/pix-pagamento/callbacks");
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataHoraInicio"].Single());
        Assert.Equal("2026-08-17", entry.RequestMessage.Query!["dataHoraFim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["pagina"].Single());
    }

    [Fact]
    public void RetrieveCallbackInRange_SinglePage_MakesOneCallAndAggregates()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/webhooks/pix-pagamento/callbacks").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 1,
                    data = new[]
                    {
                        new { webhookUrl = "https://example.com/hook", numeroTentativa = 2 }
                    }
                }));

        var callbacks = _fixture.Sdk.Banking().RetrieveCallbackInRange(
            "pix-pagamento", "2026-08-01", "2026-08-17", null);

        var callback = Assert.Single(callbacks);
        Assert.Equal(2, callback.AttemptNumber);
        Assert.Single(_fixture.Server.LogEntries
            .Where(e => e.RequestMessage.Path == "/banking/v2/webhooks/pix-pagamento/callbacks"));
    }
}
