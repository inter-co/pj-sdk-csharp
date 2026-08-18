namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class DueBillingBatchTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public DueBillingBatchTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    private static IncludeDueBillingBatchRequest BuildBatchRequest() => new IncludeDueBillingBatchRequest
    {
        Description = "Lote de agosto",
        DueBillings = new List<DueBilling>
        {
            new DueBilling
            {
                Txid = "txid-lote-item-1",
                Key = "chave-pix-lote",
                Debtor = new Debtor { Cpf = "12345678909", Name = "Fulano de Tal" },
                Value = new DueBillingValue { OriginalValue = "50.00" },
                Calendar = new DueBillingCalendar { DueDate = "2026-09-10" }
            }
        }
    };

    private static object BatchBody(long id) => new
    {
        id = id,
        descricao = "Lote de agosto",
        criacao = "2026-08-17T10:00:00Z",
        cobsv = new[]
        {
            new { txid = "txid-lote-item-1", status = "EM_PROCESSAMENTO", criacao = "2026-08-17T10:00:00Z" }
        }
    };

    [Fact]
    public void IncludeDueBillingBatch_UsaPut_ComCorpoDoLote()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv/lote-001").UsingPut())
            .RespondWith(Response.Create().WithStatusCode(200));

        _fixture.Sdk.Pix().IncludeDueBillingBatch("lote-001", BuildBatchRequest());

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv/lote-001");
        Assert.Equal("PUT", entry.RequestMessage.Method);
        Assert.Contains("\"descricao\"", entry.RequestMessage.Body);
        Assert.Contains("Lote de agosto", entry.RequestMessage.Body);
        Assert.Contains("\"cobsv\"", entry.RequestMessage.Body);
        Assert.Contains("txid-lote-item-1", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrieveDueBillingBatch_FazGet_EDesserializaLote()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv/lote-002").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(BatchBody(42)));

        DueBillingBatch batch = _fixture.Sdk.Pix().RetrieveDueBillingBatch("lote-002");

        Assert.Equal(42, batch.Id);
        Assert.Equal("Lote de agosto", batch.Description);
        Assert.Single(batch.DueBillingEntities);
        Assert.Equal("txid-lote-item-1", batch.DueBillingEntities[0].Txid);
        Assert.Equal("EM_PROCESSAMENTO", batch.DueBillingEntities[0].Status);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv/lote-002");
        Assert.Equal("GET", entry.RequestMessage.Method);
    }

    [Fact]
    public void RetrieveDueBillingBatchCollectionPage_EnviaPaginacao_ERetornaPagina()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv").UsingGet())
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
                            paginaAtual = 3,
                            itensPorPagina = 10,
                            quantidadeDePaginas = 5,
                            quantidadeTotalDeItens = 48
                        }
                    },
                    lotes = new[] { BatchBody(7) }
                }));

        DueBillingBatchPage page = _fixture.Sdk.Pix()
            .RetrieveDueBillingBatchCollectionPage("2026-08-01", "2026-08-17", 3, 10);

        Assert.Equal(5, page.GetTotalPages());
        Assert.Single(page.Batches);
        Assert.Equal(7, page.Batches[0].Id);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv");
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2026-08-17", entry.RequestMessage.Query!["fim"].Single());
        Assert.Equal("3", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("10", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
    }

    [Fact]
    public void RetrieveDueBillingBatchCollectionInRange_PaginaUnica_RetornaTodosOsLotes()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 100,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 2
                        }
                    },
                    lotes = new[] { BatchBody(1), BatchBody(2) }
                }));

        List<DueBillingBatch> batches = _fixture.Sdk.Pix()
            .RetrieveDueBillingBatchCollectionInRange("2026-08-01", "2026-08-17");

        Assert.Equal(2, batches.Count);
        Assert.Equal(1, batches[0].Id);
        Assert.Equal(2, batches[1].Id);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv");
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
    }

    [Fact]
    public void RetrieveDueBillingBatchBySituation_FazGet_NoPathDaSituacao()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv/lote-003/situacao/EM_PROCESSAMENTO").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(BatchBody(3)));

        DueBillingBatch batch = _fixture.Sdk.Pix()
            .RetrieveDueBillingBatchBySituation("lote-003", "EM_PROCESSAMENTO");

        Assert.Equal(3, batch.Id);
        Assert.Equal("EM_PROCESSAMENTO", batch.DueBillingEntities[0].Status);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv/lote-003/situacao/EM_PROCESSAMENTO");
        Assert.Equal("GET", entry.RequestMessage.Method);
    }

    [Fact]
    public void RetrieveDueBillingBatchSummary_FazGet_NoPathDoSumario()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv/lote-004/sumario").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    dataCriacaoProcessamento = "2026-08-17T10:00:00Z",
                    statusProcessamento = "CRIADA",
                    totalCobrancas = 10,
                    totalCobrancasNegadas = 1,
                    totalCobrancasCriadas = 9
                }));

        DueBillingBatchSummary summary =
            _fixture.Sdk.Pix().RetrieveDueBillingBatchSummary("lote-004");

        Assert.Equal("CRIADA", summary.ProcessingStatus);
        Assert.Equal(10, summary.TotalBilling);
        Assert.Equal(1, summary.TotalBillingDenied);
        Assert.Equal(9, summary.TotalBillingCreated);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv/lote-004/sumario");
        Assert.Equal("GET", entry.RequestMessage.Method);
    }

    [Fact]
    public void ReviewDueBillingBatch_UsaPatch_ComCorpoDoLote()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/lotecobv/lote-005").UsingPatch())
            .RespondWith(Response.Create().WithStatusCode(200));

        _fixture.Sdk.Pix().ReviewDueBillingBatch("lote-005", BuildBatchRequest());

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/lotecobv/lote-005");
        Assert.Equal("PATCH", entry.RequestMessage.Method);
        Assert.Contains("\"descricao\"", entry.RequestMessage.Body);
        Assert.Contains("\"cobsv\"", entry.RequestMessage.Body);
        Assert.Contains("txid-lote-item-1", entry.RequestMessage.Body);
    }
}
