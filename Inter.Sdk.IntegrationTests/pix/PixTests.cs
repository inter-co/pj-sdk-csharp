namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using System.Text.Json;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class PixTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public PixTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void RetrievePix_SendsGetWithE2eIdInPath_AndDeserializesBody()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/pix/E12345678202401101030abcdef123456").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    endToEndId = "E12345678202401101030abcdef123456",
                    txid = "txid-pix-001",
                    valor = "150.25",
                    chave = "chave-pix@inter.co",
                    horario = "2024-01-10T10:30:00Z",
                    infoPagador = "Pagamento de teste"
                }));

        Pix pix = _fixture.Sdk.Pix().RetrievePix("E12345678202401101030abcdef123456");

        Assert.Equal("E12345678202401101030abcdef123456", pix.EndToEndId);
        Assert.Equal("txid-pix-001", pix.Txid);
        Assert.Equal("150.25", pix.Value);
        Assert.Equal("chave-pix@inter.co", pix.Key);
        Assert.Equal("Pagamento de teste", pix.PayerInfo);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/pix/E12345678202401101030abcdef123456");
        Assert.Equal("GET", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void RetrievePixListPage_SendsPaginationAndFilterQueryParams_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/pix").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        inicio = "2024-01-01",
                        fim = "2024-01-31",
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 20,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 1
                        }
                    },
                    pix = new[]
                    {
                        new
                        {
                            endToEndId = "E98765432202401151200fedcba654321",
                            txid = "txid-pix-page",
                            valor = "99.90",
                            chave = "outra-chave@inter.co"
                        }
                    }
                }));

        var filter = new RetrievedPixFilter { TxId = "txid-pix-page", Cpf = "12345678901" };
        PixPage page = _fixture.Sdk.Pix().RetrievePixListPage("2024-01-01", "2024-01-31", 0, 20, filter);

        Assert.Equal(1, page.TotalPages);
        Assert.Single(page.PixList);
        Assert.Equal("E98765432202401151200fedcba654321", page.PixList[0].EndToEndId);
        Assert.Equal("99.90", page.PixList[0].Value);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/pix");
        Assert.Equal("GET", entry.RequestMessage.Method);
        Assert.Equal("2024-01-01", entry.RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2024-01-31", entry.RequestMessage.Query!["fim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("20", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
        Assert.Equal("txid-pix-page", entry.RequestMessage.Query!["txId"].Single());
        Assert.Equal("12345678901", entry.RequestMessage.Query!["cpf"].Single());
    }

    [Fact]
    public void RetrievePixListInRange_SinglePage_ReturnsAllItems()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/pix").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        inicio = "2024-02-01",
                        fim = "2024-02-28",
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 100,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 2
                        }
                    },
                    pix = new[]
                    {
                        new { endToEndId = "E11111111202402011000aaaaaaaaaaaa", txid = "txid-range-1", valor = "10.00" },
                        new { endToEndId = "E22222222202402021100bbbbbbbbbbbb", txid = "txid-range-2", valor = "20.00" }
                    }
                }));

        var pixList = _fixture.Sdk.Pix().RetrievePixListInRange("2024-02-01", "2024-02-28", null);

        Assert.Equal(2, pixList.Count);
        Assert.Equal("E11111111202402011000aaaaaaaaaaaa", pixList[0].EndToEndId);
        Assert.Equal("txid-range-2", pixList[1].Txid);

        var entries = _fixture.Server.LogEntries
            .Where(e => e.RequestMessage.Path == "/pix/v2/pix").ToList();
        Assert.Single(entries);
        Assert.Equal("0", entries[0].RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("2024-02-01", entries[0].RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2024-02-28", entries[0].RequestMessage.Query!["fim"].Single());
    }

    [Fact]
    public void RequestDevolution_SendsPutWithJsonBody_AndDeserializesResponse()
    {
        string path = "/pix/v2/pix/E12345678202401101030abcdef123456/devolucao/devolucao-001";

        _fixture.Server.Given(Request.Create()
                .WithPath(path).UsingPut())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    id = "devolucao-001",
                    rtrId = "D12345678202401101031abcdef654321",
                    valor = "50.00",
                    status = "EM_PROCESSAMENTO",
                    natureza = "ORIGINAL",
                    descricao = "Devolucao de teste",
                    horario = new
                    {
                        solicitacao = "2024-01-10T10:31:00Z"
                    }
                }));

        var body = new DevolutionRequestBody
        {
            Value = "50.00",
            Nature = "ORIGINAL",
            Description = "Devolucao de teste"
        };

        DetailedDevolution devolution = _fixture.Sdk.Pix()
            .RequestDevolution("E12345678202401101030abcdef123456", "devolucao-001", body);

        Assert.Equal("devolucao-001", devolution.Id);
        Assert.Equal("D12345678202401101031abcdef654321", devolution.RtrId);
        Assert.Equal("50.00", devolution.Value);
        Assert.Equal("EM_PROCESSAMENTO", devolution.Status);
        Assert.Equal("ORIGINAL", devolution.Nature);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == path);
        Assert.Equal("PUT", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());

        using var sentBody = JsonDocument.Parse(entry.RequestMessage.Body!);
        Assert.Equal("50.00", sentBody.RootElement.GetProperty("valor").GetString());
        Assert.Equal("ORIGINAL", sentBody.RootElement.GetProperty("natureza").GetString());
        Assert.Equal("Devolucao de teste", sentBody.RootElement.GetProperty("descricao").GetString());
    }

    [Fact]
    public void RetrieveDevolution_SendsGetWithIdsInPath_AndDeserializesResponse()
    {
        string path = "/pix/v2/pix/E12345678202401101030abcdef123456/devolucao/devolucao-002";

        _fixture.Server.Given(Request.Create()
                .WithPath(path).UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    id = "devolucao-002",
                    rtrId = "D87654321202401111500fedcba123456",
                    valor = "75.30",
                    status = "DEVOLVIDO",
                    motivo = "Solicitacao do pagador",
                    natureza = "ORIGINAL",
                    horario = new
                    {
                        solicitacao = "2024-01-11T15:00:00Z",
                        liquidacao = "2024-01-11T15:05:00Z"
                    }
                }));

        DetailedDevolution devolution = _fixture.Sdk.Pix()
            .RetrieveDevolution("E12345678202401101030abcdef123456", "devolucao-002");

        Assert.Equal("devolucao-002", devolution.Id);
        Assert.Equal("75.30", devolution.Value);
        Assert.Equal("DEVOLVIDO", devolution.Status);
        Assert.Equal("Solicitacao do pagador", devolution.Reason);
        Assert.NotNull(devolution.Moment);
        Assert.NotNull(devolution.Moment.Liquidation);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == path);
        Assert.Equal("GET", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }
}
