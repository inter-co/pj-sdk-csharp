namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BillingWebhookTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BillingWebhookTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IncludeWebhook_SendsPutWithWebhookUrlBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/webhook").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(204));

        _fixture.Sdk.Billing().IncludeWebhook("https://example.com/billing-hook");

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/webhook");
        Assert.Equal("PUT", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("\"webhookUrl\"", entry.RequestMessage.Body);
        Assert.Contains("https://example.com/billing-hook", entry.RequestMessage.Body);
        Assert.Contains("application/json",
            entry.RequestMessage.Headers!["Content-Type"].Single());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void RetrieveWebhook_SendsGet_AndDeserializesBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/webhook").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    webhookUrl = "https://example.com/billing-hook",
                    criacao = "2026-08-17T10:00:00"
                }));

        Webhook webhook = _fixture.Sdk.Billing().RetrieveWebhook();

        Assert.Equal("https://example.com/billing-hook", webhook.WebhookUrl);
        Assert.Equal("2026-08-17T10:00:00", webhook.CreationDate);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/webhook");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void DeleteWebhook_SendsDelete()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/webhook").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        _fixture.Sdk.Billing().DeleteWebhook();

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/webhook");
        Assert.Equal("DELETE", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void RetrieveCallbacksInRange_SinglePage_ReturnsAllCallbacks()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/webhook/callbacks").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 1,
                    totalElementos = 1,
                    ultimaPagina = true,
                    primeiraPagina = true,
                    size = 100,
                    numberOfElements = 1,
                    data = new[]
                    {
                        new
                        {
                            webhookUrl = "https://example.com/billing-hook",
                            numeroTentativa = 1,
                            dataHoraDisparo = "2026-08-17T12:00:00",
                            sucesso = true,
                            httpStatus = 200,
                            payload = new[]
                            {
                                new
                                {
                                    codigoSolicitacao = "solicitacao-123",
                                    seuNumero = "seu-numero-001",
                                    situacao = "RECEBIDO",
                                    valorTotalRecebido = "150.99",
                                    txid = "txid-abc-123"
                                }
                            }
                        }
                    }
                }));

        var callbacks = _fixture.Sdk.Billing()
            .RetrieveCallbacksInRange("2026-08-01T00:00", "2026-08-17T23:59", null!);

        Assert.Single(callbacks);
        Assert.Equal("https://example.com/billing-hook", callbacks[0].WebhookUrl);
        Assert.Equal(1, callbacks[0].AttemptNumber);
        Assert.True(callbacks[0].Success);
        Assert.Equal(200, callbacks[0].HttpStatus);
        Assert.Single(callbacks[0].Payload);
        Assert.Equal("solicitacao-123", callbacks[0].Payload[0].RequestCode);
        Assert.Equal("RECEBIDO", callbacks[0].Payload[0].Situation);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/webhook/callbacks");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01T00:00", entry.RequestMessage.Query!["dataHoraInicio"].Single());
        Assert.Equal("2026-08-17T23:59", entry.RequestMessage.Query!["dataHoraFim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["pagina"].Single());
    }

    [Fact]
    public void RetrieveCallbacksPage_SendsPaginationParams_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/webhook/callbacks").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 2,
                    totalElementos = 30,
                    ultimaPagina = false,
                    primeiraPagina = false,
                    size = 20,
                    numberOfElements = 20,
                    data = new[]
                    {
                        new
                        {
                            webhookUrl = "https://example.com/billing-hook",
                            numeroTentativa = 3,
                            dataHoraDisparo = "2026-08-16T08:30:00",
                            sucesso = false,
                            httpStatus = 500,
                            mensagemErro = "Internal Server Error"
                        }
                    }
                }));

        BillingCallbackPage page = _fixture.Sdk.Billing()
            .RetrieveCallbacksPage("2026-08-01T00:00", "2026-08-17T23:59", 1, 20, null!);

        Assert.Equal(2, page.TotalPages);
        Assert.Equal(30, page.TotalElements);
        Assert.False(page.LastPage);
        Assert.Equal(20, page.PageSize);
        Assert.Single(page.Callbacks);
        Assert.Equal(3, page.Callbacks[0].AttemptNumber);
        Assert.False(page.Callbacks[0].Success);
        Assert.Equal("Internal Server Error", page.Callbacks[0].ErrorMessage);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/webhook/callbacks");
        Assert.Equal("2026-08-01T00:00", entry.RequestMessage.Query!["dataHoraInicio"].Single());
        Assert.Equal("2026-08-17T23:59", entry.RequestMessage.Query!["dataHoraFim"].Single());
        Assert.Equal("1", entry.RequestMessage.Query!["pagina"].Single());
        Assert.Equal("20", entry.RequestMessage.Query!["itensPorPagina"].Single());
    }
}
