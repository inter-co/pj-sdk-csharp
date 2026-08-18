namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BillingTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BillingTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IssueBilling_SendsPostWithBody_AndDeserializesRequestCode()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    codigoSolicitacao = "solicitacao-123"
                }));

        var request = new BillingIssueRequest
        {
            YourNumber = "seu-numero-001",
            NominalValue = 150.99m,
            DueDate = "2026-09-01",
            ScheduledDays = 0,
            Payer = new Person
            {
                CpfCnpj = "12345678901",
                PersonType = "FISICA",
                Name = "Fulano de Tal",
                Address = "Rua Teste",
                City = "Belo Horizonte",
                State = "MG",
                ZipCode = "30110000"
            }
        };

        BillingIssueResponse response = _fixture.Sdk.Billing().IssueBilling(request);

        Assert.Equal("solicitacao-123", response.RequestCode);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("\"seuNumero\"", entry.RequestMessage.Body);
        Assert.Contains("seu-numero-001", entry.RequestMessage.Body);
        Assert.Contains("\"valorNominal\"", entry.RequestMessage.Body);
        Assert.Contains("\"dataVencimento\"", entry.RequestMessage.Body);
        Assert.Contains("2026-09-01", entry.RequestMessage.Body);
        Assert.Contains("\"pagador\"", entry.RequestMessage.Body);
        Assert.Contains("12345678901", entry.RequestMessage.Body);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void CancelBilling_SendsPostWithCancellationReason()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/solicitacao-123/cancelar").UsingPost())
            .RespondWith(Response.Create().WithStatusCode(202));

        _fixture.Sdk.Billing().CancelBilling("solicitacao-123", "APEDIDODOCLIENTE");

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/solicitacao-123/cancelar");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("\"motivoCancelamento\"", entry.RequestMessage.Body);
        Assert.Contains("APEDIDODOCLIENTE", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrieveBilling_SendsGet_AndDeserializesBillingSlipAndPix()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/solicitacao-123").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    cobranca = new
                    {
                        codigoSolicitacao = "solicitacao-123",
                        seuNumero = "seu-numero-001",
                        dataEmissao = "2026-08-17",
                        dataVencimento = "2026-09-01",
                        valorNominal = 150.99,
                        tipoCobranca = "SIMPLES",
                        situacao = "RECEBIDO",
                        dataSituacao = "2026-08-20",
                        valorTotalRecebido = "150.99"
                    },
                    boleto = new
                    {
                        nossoNumero = "00712345678",
                        codigoBarras = "00190000090312345678901234567890123456789012",
                        linhaDigitavel = "00190.00009 03123.456789 01234.567890 1 23456789012345"
                    },
                    pix = new
                    {
                        txid = "txid-abc-123",
                        pixCopiaECola = "00020101021226770014BR.GOV.BCB.PIX"
                    }
                }));

        RetrievedBilling retrieved = _fixture.Sdk.Billing().RetrieveBilling("solicitacao-123");

        Assert.Equal("solicitacao-123", retrieved.Billing.RequestCode);
        Assert.Equal("seu-numero-001", retrieved.Billing.YourNumber);
        Assert.Equal(150.99m, retrieved.Billing.NominalValue);
        Assert.Equal("RECEBIDO", retrieved.Billing.Situation);
        Assert.Equal("00712345678", retrieved.Slip.OurNumber);
        Assert.Equal("00190000090312345678901234567890123456789012", retrieved.Slip.Barcode);
        Assert.Equal("txid-abc-123", retrieved.Pix.TransactionId);
        Assert.Equal("00020101021226770014BR.GOV.BCB.PIX", retrieved.Pix.PixCopyAndPaste);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/solicitacao-123");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void RetrieveBillingCollectionInRange_SinglePage_ReturnsAllUnits()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 1,
                    totalElementos = 1,
                    ultimaPagina = true,
                    primeiraPagina = true,
                    tamanhoPagina = 100,
                    numeroDeElementos = 1,
                    cobrancas = new[]
                    {
                        new
                        {
                            cobranca = new
                            {
                                codigoSolicitacao = "solicitacao-777",
                                seuNumero = "seu-numero-777",
                                dataVencimento = "2026-09-15",
                                valorNominal = "99.90",
                                situacao = "EMABERTO"
                            },
                            boleto = new { nossoNumero = "00799999999" },
                            pix = new { txid = "txid-777" }
                        }
                    }
                }));

        var billings = _fixture.Sdk.Billing()
            .RetrieveBillingCollectionInRange("2026-08-01", "2026-08-31", null!, null!);

        Assert.Single(billings);
        Assert.Equal("solicitacao-777", billings[0].Billing.RequestCode);
        Assert.Equal("99.90", billings[0].Billing.NominalValue);
        Assert.Equal("00799999999", billings[0].Slip.OurNumber);
        Assert.Equal("txid-777", billings[0].Pix.TransactionId);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicial"].Single());
        Assert.Equal("2026-08-31", entry.RequestMessage.Query!["dataFinal"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
    }

    [Fact]
    public void RetrieveBillingCollectionPage_SendsPaginationParams_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    totalPaginas = 3,
                    totalElementos = 25,
                    ultimaPagina = false,
                    primeiraPagina = false,
                    tamanhoPagina = 10,
                    numeroDeElementos = 10,
                    cobrancas = new[]
                    {
                        new
                        {
                            cobranca = new
                            {
                                codigoSolicitacao = "solicitacao-888",
                                seuNumero = "seu-numero-888",
                                valorNominal = "10.00",
                                situacao = "EMABERTO"
                            }
                        }
                    }
                }));

        BillingPage page = _fixture.Sdk.Billing()
            .RetrieveBillingCollectionPage("2026-08-01", "2026-08-31", 1, 10, null!, null!);

        Assert.Equal(3, page.TotalPages);
        Assert.Equal(25, page.TotalElements);
        Assert.False(page.LastPage);
        Assert.Equal(10, page.PageSize);
        Assert.Single(page.Billings);
        Assert.Equal("solicitacao-888", page.Billings[0].Billing.RequestCode);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas");
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicial"].Single());
        Assert.Equal("2026-08-31", entry.RequestMessage.Query!["dataFinal"].Single());
        Assert.Equal("1", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("10", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
    }

    [Fact]
    public void RetrieveBillingPdf_WritesDecodedPdfToFile()
    {
        byte[] pdfBytes = System.Text.Encoding.ASCII.GetBytes("%PDF-1.4 conteudo de teste");
        string base64Pdf = Convert.ToBase64String(pdfBytes);

        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/solicitacao-123/pdf").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new { pdf = base64Pdf }));

        string file = Path.Combine(Path.GetTempPath(), $"billing-{Guid.NewGuid():N}.pdf");

        try
        {
            _fixture.Sdk.Billing().RetrieveBillingPdf("solicitacao-123", file);

            Assert.True(File.Exists(file));
            Assert.Equal(pdfBytes, File.ReadAllBytes(file));

            var entry = _fixture.Server.LogEntries
                .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/solicitacao-123/pdf");
            Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        }
        finally
        {
            File.Delete(file);
        }
    }

    [Fact]
    public void RetrieveBillingSummary_SendsDates_AndDeserializesItems()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/cobranca/v3/cobrancas/sumario").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new[]
                {
                    new { situacao = "RECEBIDO", quantidade = 5, valor = 750.50 },
                    new { situacao = "EMABERTO", quantidade = 2, valor = 200.00 }
                }));

        Summary summary = _fixture.Sdk.Billing()
            .RetrieveBillingSummary("2026-08-01", "2026-08-31", null!);

        Assert.Equal(2, summary.Count);
        Assert.Equal("RECEBIDO", summary[0].Situation);
        Assert.Equal(5, summary[0].Quantity);
        Assert.Equal(750.50m, summary[0].Value);
        Assert.Equal("EMABERTO", summary[1].Situation);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/cobranca/v3/cobrancas/sumario");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicial"].Single());
        Assert.Equal("2026-08-31", entry.RequestMessage.Query!["dataFinal"].Single());
    }
}
