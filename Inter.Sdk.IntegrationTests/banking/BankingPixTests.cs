namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BankingPixTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BankingPixTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IncludePix_SendsPostWithBody_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pix").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    tipoRetorno = "PROCESSADO",
                    endToEndId = "E00416968202608171030abcdef123456",
                    codigoSolicitacao = "pix-req-001",
                    dataPagamento = "2026-08-17",
                    codigoAgendamento = (string?)null,
                    dataOperacao = "2026-08-17",
                    horaPagamento = "10:30:00"
                }));

        var pix = new BankingPix
        {
            Amount = "250.00",
            Description = "Pagamento de servico",
            Recipient = new Recipient
            {
                Type = "CHAVE",
                KeyValue = "fulano@email.com"
            }
        };

        IncludePixResponse response = _fixture.Sdk.Banking().IncludePix(pix);

        Assert.Equal("PROCESSADO", response.ReturnType);
        Assert.Equal("E00416968202608171030abcdef123456", response.EndToEndId);
        Assert.Equal("pix-req-001", response.RequestCode);
        Assert.Equal("2026-08-17", response.PaymentDate);
        Assert.Equal("10:30:00", response.PaymentHour);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pix");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("250.00", entry.RequestMessage.Body);
        Assert.Contains("destinatario", entry.RequestMessage.Body);
        Assert.Contains("CHAVE", entry.RequestMessage.Body);
        Assert.Contains("fulano@email.com", entry.RequestMessage.Body);
        Assert.Contains("application/json",
            entry.RequestMessage.Headers!["Content-Type"].Single());
    }

    [Fact]
    public void RetrievePix_SendsGetWithRequestCode_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pix/pix-req-001").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    transacaoPix = new
                    {
                        contaCorrente = "123456-7",
                        endToEnd = "E00416968202608171030abcdef123456",
                        valor = 250.00,
                        status = "PIX_ENVIADO",
                        dataHoraMovimento = "2026-08-17T10:30:00",
                        dataHoraSolicitacao = "2026-08-17T10:29:55",
                        chave = "fulano@email.com",
                        codigoSolicitacao = "pix-req-001"
                    },
                    historico = new[]
                    {
                        new { status = "TRANSACAO_CRIADA", dataHoraEvento = "2026-08-17T10:29:55" },
                        new { status = "PIX_ENVIADO", dataHoraEvento = "2026-08-17T10:30:00" }
                    }
                }));

        RetrievePixResponse response = _fixture.Sdk.Banking().RetrievePix("pix-req-001");

        Assert.Equal("123456-7", response.PixTransaction.Account);
        Assert.Equal("E00416968202608171030abcdef123456", response.PixTransaction.EndToEnd);
        Assert.Equal(250.00m, response.PixTransaction.Value);
        Assert.Equal("PIX_ENVIADO", response.PixTransaction.Status);
        Assert.Equal("fulano@email.com", response.PixTransaction.Key);
        Assert.Equal("pix-req-001", response.PixTransaction.RequestCode);

        Assert.Equal(2, response.History.Count);
        Assert.Equal("TRANSACAO_CRIADA", response.History[0].Status);
        Assert.Equal("2026-08-17T10:30:00", response.History[1].EventDateTime);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pix/pix-req-001");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }
}
