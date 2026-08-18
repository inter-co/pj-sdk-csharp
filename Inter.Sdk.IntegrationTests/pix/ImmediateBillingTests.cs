namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class ImmediateBillingTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public ImmediateBillingTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    private static PixBilling BuildBilling(string txid) => new PixBilling
    {
        Txid = txid,
        Calendar = new Calendar { Expiration = 3600 },
        Debtor = new Debtor { Cpf = "12345678909", Name = "Fulano de Tal" },
        Value = new PixValue { Original = "100.50" },
        Key = "chave-pix-teste",
        PayerRequest = "Pedido de teste"
    };

    private static object GeneratedBillingBody(string txid) => new
    {
        txid = txid,
        chave = "chave-pix-teste",
        status = "ATIVA",
        pixCopiaECola = "00020126580014br.gov.bcb.pix",
        revisao = 0,
        valor = new { original = "100.50" },
        calendario = new { expiracao = 3600, criacao = "2026-08-17T10:00:00Z" },
        devedor = new { cpf = "12345678909", nome = "Fulano de Tal" }
    };

    [Fact]
    public void IncludeImmediateBilling_SemTxid_UsaPost_EDesserializaResposta()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(GeneratedBillingBody("txid-gerado-001")));

        GeneratedImmediateBilling result =
            _fixture.Sdk.Pix().IncludeImmediateBilling(BuildBilling(null));

        Assert.Equal("txid-gerado-001", result.Txid);
        Assert.Equal("ATIVA", result.Status);
        Assert.Equal("chave-pix-teste", result.Key);
        Assert.Equal("100.50", result.Value.Original);
        Assert.Equal(0, result.Revision);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob");
        Assert.Equal("POST", entry.RequestMessage.Method);
        Assert.Contains("\"chave\"", entry.RequestMessage.Body);
        Assert.Contains("chave-pix-teste", entry.RequestMessage.Body);
        Assert.Contains("12345678909", entry.RequestMessage.Body);
    }

    [Fact]
    public void IncludeImmediateBilling_ComTxid_UsaPut_NoPathDoTxid()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob/txid-put-001").UsingPut())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(GeneratedBillingBody("txid-put-001")));

        GeneratedImmediateBilling result =
            _fixture.Sdk.Pix().IncludeImmediateBilling(BuildBilling("txid-put-001"));

        Assert.Equal("txid-put-001", result.Txid);
        Assert.Equal("00020126580014br.gov.bcb.pix", result.PixCopyPaste);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob/txid-put-001");
        Assert.Equal("PUT", entry.RequestMessage.Method);
        Assert.Contains("\"txid\"", entry.RequestMessage.Body);
        Assert.Contains("txid-put-001", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrieveImmediateBilling_FazGet_EDesserializaDetalhes()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob/txid-get-001").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    txid = "txid-get-001",
                    chave = "chave-pix-teste",
                    status = "CONCLUIDA",
                    pixCopiaECola = "00020126copiaecola",
                    revisao = 2,
                    valor = new { original = "250.00" },
                    calendario = new { expiracao = 7200, criacao = "2026-08-17T10:00:00Z" },
                    devedor = new { cpf = "12345678909", nome = "Fulano de Tal" },
                    solicitacaoPagador = "Pagar até amanhã"
                }));

        DetailedImmediatePixBilling billing =
            _fixture.Sdk.Pix().RetrieveImmediateBilling("txid-get-001");

        Assert.Equal("txid-get-001", billing.Txid);
        Assert.Equal("CONCLUIDA", billing.Status);
        Assert.Equal("250.00", billing.Value.Original);
        Assert.Equal(2, billing.Revision);
        Assert.Equal("Fulano de Tal", billing.Debtor.Name);
        Assert.Equal("Pagar até amanhã", billing.PayerRequest);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob/txid-get-001");
        Assert.Equal("GET", entry.RequestMessage.Method);
    }

    [Fact]
    public void RetrieveImmediateBillingCollectionInRange_ComFiltro_EnviaQueryParams()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob").UsingGet())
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
                            quantidadeTotalDeItens = 1
                        }
                    },
                    cobs = new[]
                    {
                        new
                        {
                            txid = "txid-lista-001",
                            status = "CONCLUIDA",
                            valor = new { original = "10.00" }
                        }
                    }
                }));

        var filter = new RetrieveImmediateBillingsFilter
        {
            Cpf = "12345678909",
            Status = "CONCLUIDA"
        };

        List<DetailedImmediatePixBilling> billings = _fixture.Sdk.Pix()
            .RetrieveImmediateBillingCollectionInRange("2026-08-01", "2026-08-17", filter);

        Assert.Single(billings);
        Assert.Equal("txid-lista-001", billings[0].Txid);
        Assert.Equal("CONCLUIDA", billings[0].Status);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob");
        Assert.Contains("&cpf=12345678909", entry.RequestMessage.Url);
        Assert.Contains("&status=CONCLUIDA", entry.RequestMessage.Url);
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2026-08-17", entry.RequestMessage.Query!["fim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
    }

    [Fact]
    public void RetrieveImmediateBillingCollectionPage_EnviaPaginacao_ERetornaPagina()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        paginacao = new
                        {
                            paginaAtual = 2,
                            itensPorPagina = 50,
                            quantidadeDePaginas = 3,
                            quantidadeTotalDeItens = 120
                        }
                    },
                    cobs = new[]
                    {
                        new { txid = "txid-pag-001", status = "ATIVA" },
                        new { txid = "txid-pag-002", status = "ATIVA" }
                    }
                }));

        PixBillingPage page = _fixture.Sdk.Pix()
            .RetrieveImmediateBillingCollectionPage("2026-08-01", "2026-08-17", 2, 50, null);

        Assert.Equal(3, page.TotalPages);
        Assert.Equal(2, page.Billings.Count);
        Assert.Equal("txid-pag-001", page.Billings[0].Txid);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob");
        Assert.Equal("2", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("50", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
    }

    [Fact]
    public void ReviewImmediateBilling_UsaPatch_NoPathDoTxid()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/cob/txid-rev-001").UsingPatch())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(GeneratedBillingBody("txid-rev-001")));

        GeneratedImmediateBilling result =
            _fixture.Sdk.Pix().ReviewImmediateBilling(BuildBilling("txid-rev-001"));

        Assert.Equal("txid-rev-001", result.Txid);
        Assert.Equal("ATIVA", result.Status);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/cob/txid-rev-001");
        Assert.Equal("PATCH", entry.RequestMessage.Method);
        Assert.Contains("\"valor\"", entry.RequestMessage.Body);
        Assert.Contains("100.50", entry.RequestMessage.Body);
    }
}
