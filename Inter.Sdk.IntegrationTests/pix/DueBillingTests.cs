namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class DueBillingTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public DueBillingTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    private static DueBilling BuildDueBilling(string txid) => new DueBilling
    {
        Txid = txid,
        Key = "chave-pix-venc",
        PayerRequest = "Cobrança com vencimento",
        Debtor = new Debtor { Cpf = "12345678909", Name = "Fulano de Tal" },
        Value = new DueBillingValue { OriginalValue = "300.00" },
        Calendar = new DueBillingCalendar
        {
            DueDate = "2026-09-01",
            ValidityAfterExpiration = 30
        }
    };

    private static object GeneratedDueBillingBody(string txid) => new
    {
        txid = txid,
        chave = "chave-pix-venc",
        status = "ATIVA",
        pixCopiaECola = "00020126580014br.gov.bcb.pix-cobv",
        revisao = 0,
        valor = new { original = "300.00" },
        calendario = new
        {
            criacao = "2026-08-17T10:00:00Z",
            dataDeVencimento = "2026-09-01",
            validadeAposVencimento = 30
        },
        devedor = new { cpf = "12345678909", nome = "Fulano de Tal" }
    };

    [Fact]
    public void IncludeDuePixBilling_UsaPut_NoPathDoTxid()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cobv/txid-cobv-001").UsingPut())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(GeneratedDueBillingBody("txid-cobv-001")));

        GeneratedDueBilling result = _fixture.Sdk.Pix()
            .IncludeDuePixBilling("txid-cobv-001", BuildDueBilling("txid-cobv-001"));

        Assert.Equal("txid-cobv-001", result.Txid);
        Assert.Equal("ATIVA", result.Status);
        Assert.Equal("chave-pix-venc", result.Key);
        Assert.Equal("300.00", result.Value.OriginalValue);
        Assert.Equal("2026-09-01", result.Calendar.DueDate);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cobv/txid-cobv-001");
        Assert.Equal("PUT", entry.RequestMessage.Method);
        Assert.Contains("\"chave\"", entry.RequestMessage.Body);
        Assert.Contains("\"dataDeVencimento\"", entry.RequestMessage.Body);
        Assert.Contains("2026-09-01", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrieveDuePixBilling_FazGet_EDesserializaDetalhes()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cobv/txid-cobv-002").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    txid = "txid-cobv-002",
                    chave = "chave-pix-venc",
                    status = "CONCLUIDA",
                    revisao = 1,
                    pixCopiaECola = "00020126copiaecolacobv",
                    valor = new { original = "300.00" },
                    calendario = new
                    {
                        criacao = "2026-08-17T10:00:00Z",
                        dataDeVencimento = "2026-09-01"
                    },
                    devedor = new { cpf = "12345678909", nome = "Fulano de Tal" }
                }));

        DetailedDuePixBilling billing =
            _fixture.Sdk.Pix().RetrieveDuePixBilling("txid-cobv-002");

        Assert.Equal("txid-cobv-002", billing.Txid);
        Assert.Equal("CONCLUIDA", billing.Status);
        Assert.Equal(1, billing.Revision);
        Assert.Equal("00020126copiaecolacobv", billing.PixCopyAndPaste);
        Assert.Equal("300.00", billing.Value.OriginalValue);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cobv/txid-cobv-002");
        Assert.Equal("GET", entry.RequestMessage.Method);
    }

    [Fact]
    public void RetrieveBillingCollectionInRange_ComFiltroCpfStatus_EnviaQueryParams()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cobv").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        inicio = "2026-08-01",
                        fim = "2026-08-17",
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 100,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 2
                        }
                    },
                    cobs = new[]
                    {
                        new { txid = "txid-cobv-r1", status = "ATIVA", valor = new { original = "10.00" } },
                        new { txid = "txid-cobv-r2", status = "ATIVA", valor = new { original = "20.00" } }
                    }
                }));

        var filter = new RetrieveDueBillingFilter
        {
            Cpf = "12345678909",
            Status = "ATIVA"
        };

        List<DetailedDuePixBilling> billings = _fixture.Sdk.Pix()
            .RetrieveBillingCollectionInRange("2026-08-01", "2026-08-17", filter);

        Assert.Equal(2, billings.Count);
        Assert.Equal("txid-cobv-r1", billings[0].Txid);
        Assert.Equal("20.00", billings[1].Value.OriginalValue);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cobv");
        Assert.Contains("&cpf=12345678909", entry.RequestMessage.Url);
        Assert.Contains("&status=ATIVA", entry.RequestMessage.Url);
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2026-08-17", entry.RequestMessage.Query!["fim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
    }

    [Fact]
    public void RetrieveDueBillingCollectionPage_EnviaPaginacao_ERetornaPagina()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cobv").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        paginacao = new
                        {
                            paginaAtual = 1,
                            itensPorPagina = 25,
                            quantidadeDePaginas = 4,
                            quantidadeTotalDeItens = 90
                        }
                    },
                    cobs = new[]
                    {
                        new { txid = "txid-cobv-p1", status = "ATIVA" }
                    }
                }));

        DueBillingPage page = _fixture.Sdk.Pix()
            .RetrieveDueBillingCollectionPage("2026-08-01", "2026-08-17", 1, 25, null);

        Assert.Equal(4, page.GetTotalPages());
        Assert.Single(page.DueBillings);
        Assert.Equal("txid-cobv-p1", page.DueBillings[0].Txid);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cobv");
        Assert.Equal("1", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("25", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
    }

    [Fact]
    public void ReviewDuePixBilling_UsaPatch_NoPathDoTxid()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cobv/txid-cobv-003").UsingPatch())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(GeneratedDueBillingBody("txid-cobv-003")));

        GeneratedDueBilling result = _fixture.Sdk.Pix()
            .ReviewDuePixBilling("txid-cobv-003", BuildDueBilling("txid-cobv-003"));

        Assert.Equal("txid-cobv-003", result.Txid);
        Assert.Equal("ATIVA", result.Status);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cobv/txid-cobv-003");
        Assert.Equal("PATCH", entry.RequestMessage.Method);
        Assert.Contains("\"valor\"", entry.RequestMessage.Body);
        Assert.Contains("300.00", entry.RequestMessage.Body);
    }
}
