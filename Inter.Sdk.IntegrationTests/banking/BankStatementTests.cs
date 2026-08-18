namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using System.Text;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BankStatementTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BankStatementTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void RetrieveStatement_SendsDateRange_AndDeserializesTransactions()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/extrato").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    transacoes = new[]
                    {
                        new
                        {
                            cpmf = "0",
                            dataEntrada = "2026-08-01",
                            tipoTransacao = "PIX",
                            tipoOperacao = "C",
                            valor = "150.00",
                            titulo = "Pix recebido",
                            descricao = "Recebimento de Pix"
                        }
                    }
                }));

        BankStatement statement = _fixture.Sdk.Banking()
            .RetrieveStatement("2026-08-01", "2026-08-15");

        Assert.Single(statement.Transactions);
        Transaction transaction = statement.Transactions[0];
        Assert.Equal("2026-08-01", transaction.EntryDate);
        Assert.Equal("PIX", transaction.TransactionType);
        Assert.Equal("C", transaction.OperationType);
        Assert.Equal("150.00", transaction.Value);
        Assert.Equal("Pix recebido", transaction.Title);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/extrato");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicio"].Single());
        Assert.Equal("2026-08-15", entry.RequestMessage.Query!["dataFim"].Single());
    }

    [Fact]
    public void RetrieveStatementInPdf_DecodesBase64_AndWritesFile()
    {
        byte[] pdfBytes = Encoding.UTF8.GetBytes("%PDF-1.4 conteudo-fake");
        string base64 = Convert.ToBase64String(pdfBytes);

        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/extrato/exportar").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new { pdf = base64 }));

        string file = Path.Combine(Path.GetTempPath(),
            $"inter-sdk-extrato-{Guid.NewGuid():N}.pdf");
        try
        {
            _fixture.Sdk.Banking().RetrieveStatementInPdf("2026-08-01", "2026-08-15", file);

            Assert.True(File.Exists(file));
            Assert.Equal(pdfBytes, File.ReadAllBytes(file));

            var entry = _fixture.Server.LogEntries
                .Single(e => e.RequestMessage.Path == "/banking/v2/extrato/exportar");
            Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
            Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicio"].Single());
            Assert.Equal("2026-08-15", entry.RequestMessage.Query!["dataFim"].Single());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void RetrieveEnrichedStatementInRange_SinglePage_ReturnsAllTransactions()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/extrato/completo").UsingGet())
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
                    transacoes = new[]
                    {
                        new
                        {
                            idTransacao = "abc-123",
                            dataInclusao = "2026-08-02",
                            dataTransacao = "2026-08-02",
                            tipoTransacao = "PIX",
                            tipoOperacao = "D",
                            valor = "99.90",
                            titulo = "Pix enviado",
                            descricao = "Pagamento Pix"
                        }
                    }
                }));

        List<EnrichedTransaction> transactions = _fixture.Sdk.Banking()
            .RetrieveEnrichedStatementInRange("2026-08-01", "2026-08-15", null);

        Assert.Single(transactions);
        Assert.Equal("abc-123", transactions[0].TransactionId);
        Assert.Equal("PIX", transactions[0].TransactionType);
        Assert.Equal("D", transactions[0].OperationType);
        Assert.Equal("99.90", transactions[0].Value);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/extrato/completo");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicio"].Single());
        Assert.Equal("2026-08-15", entry.RequestMessage.Query!["dataFim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["pagina"].Single());
    }

    [Fact]
    public void RetrieveEnrichedStatementPage_SendsPageAndFilters_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/extrato/completo").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 3,
                    totalElementos = 120,
                    ultimaPagina = false,
                    primeiraPagina = false,
                    tamanhoPagina = 50,
                    numeroDeElementos = 50,
                    transacoes = new[]
                    {
                        new
                        {
                            idTransacao = "tx-page-1",
                            tipoTransacao = "BOLETO",
                            tipoOperacao = "D",
                            valor = "10.00"
                        }
                    }
                }));

        var filter = new FilterRetrieveEnrichedStatement
        {
            OperationType = "D",
            TransactionType = "BOLETO"
        };

        EnrichedBankStatementPage page = _fixture.Sdk.Banking()
            .RetrieveEnrichedStatementPage("2026-08-01", "2026-08-15", filter, 1);

        Assert.Equal(3, page.TotalPages);
        Assert.Equal(120, page.TotalElements);
        Assert.False(page.LastPage);
        Assert.Equal(50, page.PageSize);
        Assert.Single(page.Transactions);
        Assert.Equal("tx-page-1", page.Transactions[0].TransactionId);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/extrato/completo");
        Assert.Equal("1", entry.RequestMessage.Query!["pagina"].Single());
        Assert.Equal("D", entry.RequestMessage.Query!["tipoOperacao"].Single());
        Assert.Equal("BOLETO", entry.RequestMessage.Query!["tipoTransacao"].Single());
    }

    [Fact]
    public void RetrieveEnrichedStatement_SendsPageSize_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/extrato/completo").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 1,
                    totalElementos = 1,
                    ultimaPagina = true,
                    primeiraPagina = true,
                    tamanhoPagina = 10,
                    numeroDeElementos = 1,
                    transacoes = new[]
                    {
                        new
                        {
                            idTransacao = "tx-size-1",
                            tipoTransacao = "PIX",
                            tipoOperacao = "C",
                            valor = "55.55"
                        }
                    }
                }));

        EnrichedBankStatementPage page = _fixture.Sdk.Banking()
            .RetrieveEnrichedStatement("2026-08-01", "2026-08-15", null, 0, 10);

        Assert.Equal(1, page.TotalPages);
        Assert.Equal(10, page.PageSize);
        Assert.Equal("tx-size-1", page.Transactions.Single().TransactionId);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/extrato/completo");
        Assert.Equal("0", entry.RequestMessage.Query!["pagina"].Single());
        Assert.Equal("10", entry.RequestMessage.Query!["tamanhoPagina"].Single());
    }
}
