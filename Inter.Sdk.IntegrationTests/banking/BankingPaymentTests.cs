namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class BankingPaymentTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public BankingPaymentTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IncludePayment_SendsPostWithBody_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    quantidadeAprovadores = 1,
                    statusPagamento = "REALIZADO",
                    codigoTransacao = "tx-boleto-001",
                    titulo = "Pagamento incluido",
                    mensagem = "Pagamento efetuado com sucesso"
                }));

        var payment = new BilletPayment
        {
            Barcode = "34191790010104351004791020150008291070026000",
            AmountToPay = 100.50m,
            PaymentDate = "2026-08-17",
            DueDate = "2026-08-20",
            BeneficiaryDocument = "12345678000199"
        };

        IncludePaymentResponse response = _fixture.Sdk.Banking().IncludePayment(payment);

        Assert.Equal(1, response.NumberOfApprovers);
        Assert.Equal("REALIZADO", response.PaymentStatus);
        Assert.Equal("tx-boleto-001", response.TransactionCode);
        Assert.Equal("Pagamento efetuado com sucesso", response.Message);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("34191790010104351004791020150008291070026000", entry.RequestMessage.Body);
        Assert.Contains("codBarraLinhaDigitavel", entry.RequestMessage.Body);
        Assert.Contains("valorPagar", entry.RequestMessage.Body);
        Assert.Contains("2026-08-17", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrievePaymentsInRange_SendsDatesAndFilters_AndDeserializesList()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new[]
                {
                    new
                    {
                        codigoTransacao = "tx-001",
                        codigoBarra = "34191790010104351004791020150008291070026000",
                        tipo = "BOLETO",
                        dataVencimentoDigitada = "2026-08-20",
                        dataPagamento = "2026-08-15",
                        valorPago = 100.50,
                        valorNominal = 100.50,
                        statusPagamento = "REALIZADO",
                        aprovacoesNecessarias = 1,
                        aprovacoesRealizadas = 1,
                        nomeBeneficiario = "Fornecedor LTDA"
                    }
                }));

        var filter = new PaymentSearchFilter
        {
            TransactionCode = "tx-001",
            FilterDateBy = "PAGAMENTO"
        };

        List<Payment> payments = _fixture.Sdk.Banking()
            .RetrievePaymentsInRange("2026-08-01", "2026-08-15", filter);

        Assert.Single(payments);
        Assert.Equal("tx-001", payments[0].TransactionCode);
        Assert.Equal(100.50m, payments[0].AmountPaid);
        Assert.Equal("REALIZADO", payments[0].PaymentStatus);
        Assert.Equal("Fornecedor LTDA", payments[0].BeneficiaryName);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicio"].Single());
        Assert.Equal("2026-08-15", entry.RequestMessage.Query!["dataFim"].Single());
        Assert.Equal("tx-001", entry.RequestMessage.Query!["codigoTransacao"].Single());
        Assert.Equal("PAGAMENTO", entry.RequestMessage.Query!["filtrarDataPor"].Single());
    }

    [Fact]
    public void IncludeDarfPayment_SendsPostWithBody_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento/darf").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    quantidadeAprovadores = "1",
                    autenticacao = "AUTH-DARF-123",
                    dataPagamento = "2026-08-17",
                    tipoRetorno = "PROCESSADO",
                    codigoSolicitacao = "darf-req-001"
                }));

        var darf = new DarfPayment
        {
            CnpjOrCpf = "12345678000199",
            RevenueCode = "0220",
            DueDate = "2026-08-25",
            Description = "DARF mensal",
            EnterpriseName = "Empresa LTDA",
            AssessmentPeriod = "2026-07-01",
            PrincipalValue = "150.00"
        };

        IncludeDarfPaymentResponse response = _fixture.Sdk.Banking().IncludeDarfPayment(darf);

        Assert.Equal("1", response.ApproverQuantity);
        Assert.Equal("AUTH-DARF-123", response.Authentication);
        Assert.Equal("PROCESSADO", response.ReturnType);
        Assert.Equal("darf-req-001", response.RequestCode);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento/darf");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("cnpjCpf", entry.RequestMessage.Body);
        Assert.Contains("12345678000199", entry.RequestMessage.Body);
        Assert.Contains("codigoReceita", entry.RequestMessage.Body);
        Assert.Contains("0220", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrieveDarfPaymentsInRange_SendsDatesAndFilters_AndDeserializesList()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento/darf").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new[]
                {
                    new
                    {
                        codigoSolicitacao = "darf-req-001",
                        tipoDarf = "PRETO",
                        valor = 150.00,
                        valorMulta = 5.00,
                        valorJuros = 2.50,
                        valorTotal = 157.50,
                        periodoApuracao = "2026-07-01",
                        dataPagamento = "2026-08-15",
                        dataVencimento = "2026-08-25",
                        codigoReceita = "0220",
                        statusPagamento = "REALIZADO",
                        cnpjCpf = "12345678000199",
                        aprovacoesNecessarias = 1,
                        aprovacoesRealizadas = 1
                    }
                }));

        var filter = new DarfPaymentSearchFilter
        {
            RevenueCode = "0220",
            FilterDateBy = "PAGAMENTO"
        };

        List<DarfPaymentResponse> payments = _fixture.Sdk.Banking()
            .RetrieveDarfPaymentsInRange("2026-08-01", "2026-08-15", filter);

        Assert.Single(payments);
        Assert.Equal("darf-req-001", payments[0].RequestCode);
        Assert.Equal(157.50m, payments[0].TotalAmount);
        Assert.Equal("0220", payments[0].RevenueCode);
        Assert.Equal("REALIZADO", payments[0].PaymentStatus);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento/darf");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("2026-08-01", entry.RequestMessage.Query!["dataInicio"].Single());
        Assert.Equal("2026-08-15", entry.RequestMessage.Query!["dataFim"].Single());
        Assert.Equal("0220", entry.RequestMessage.Query!["codigoReceita"].Single());
        Assert.Equal("PAGAMENTO", entry.RequestMessage.Query!["filtrarDataPor"].Single());
    }

    [Fact]
    public void IncludeBatchPayment_SendsPostWithBatchBody_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento/lote").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    idLote = "lote-abc-123",
                    status = "EM_PROCESSAMENTO",
                    meuIdentificador = "meu-lote-001",
                    qtdePagamentos = 2
                }));

        var payments = new List<BatchItem>
        {
            new BatchItem
            {
                PaymentType = "BOLETO",
                Barcode = "34191790010104351004791020150008291070026000",
                AmountToPay = 100.50m,
                PaymentDate = "2026-08-17"
            },
            new BatchItem
            {
                PaymentType = "DARF",
                CnpjOrCpf = "12345678000199",
                RevenueCode = "0220",
                PrincipalValue = "150.00",
                PaymentDate = "2026-08-17"
            }
        };

        IncludeBatchPaymentResponse response = _fixture.Sdk.Banking()
            .IncludeBatchPayment("meu-lote-001", payments);

        Assert.Equal("lote-abc-123", response.BatchId);
        Assert.Equal("EM_PROCESSAMENTO", response.Status);
        Assert.Equal("meu-lote-001", response.MyIdentifier);
        Assert.Equal(2, response.PaymentQuantity);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento/lote");
        Assert.Equal("POST", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Contains("meuIdentificador", entry.RequestMessage.Body);
        Assert.Contains("meu-lote-001", entry.RequestMessage.Body);
        Assert.Contains("pagamentos", entry.RequestMessage.Body);
        Assert.Contains("DARF", entry.RequestMessage.Body);
        Assert.Contains("34191790010104351004791020150008291070026000", entry.RequestMessage.Body);
    }

    [Fact]
    public void RetrievePaymentBatch_SendsGetWithBatchId_AndDeserializesBatch()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento/lote/lote-abc-123").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    contaCorrente = "123456-7",
                    dataCriacao = "2026-08-17",
                    idLote = "lote-abc-123",
                    status = "PROCESSADO",
                    meuIdentificador = "meu-lote-001",
                    qtdePagamentos = 1,
                    pagamentos = new[]
                    {
                        new
                        {
                            tipoPagamento = "BOLETO",
                            detalhe = "Pagamento de boleto",
                            idTransacao = "tx-lote-1",
                            status = "REALIZADO",
                            codBarraLinhaDigitavel = "34191790010104351004791020150008291070026000",
                            valorPagar = 100.50
                        }
                    }
                }));

        BatchProcessing batch = _fixture.Sdk.Banking().RetrievePaymentBatch("lote-abc-123");

        Assert.Equal("lote-abc-123", batch.BatchId);
        Assert.Equal("PROCESSADO", batch.Status);
        Assert.Equal("meu-lote-001", batch.MyIdentifier);
        Assert.Equal(1, batch.PaymentQuantity);
        Assert.Single(batch.Payments);
        Assert.Equal("BOLETO", batch.Payments[0].PaymentType);
        Assert.Equal("tx-lote-1", batch.Payments[0].TransactionId);
        Assert.Equal(100.50m, batch.Payments[0].AmountToPay);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento/lote/lote-abc-123");
        Assert.Equal("GET", entry.RequestMessage.Method.ToUpperInvariant());
    }

    [Fact]
    public void PaymentSchedulingCancel_SendsDeleteWithTransactionCode()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/banking/v2/pagamento/tx-agendado-001").UsingDelete())
            .RespondWith(Response.Create().WithStatusCode(204));

        _fixture.Sdk.Banking().PaymentSchedulingCancel("tx-agendado-001");

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/banking/v2/pagamento/tx-agendado-001");
        Assert.Equal("DELETE", entry.RequestMessage.Method.ToUpperInvariant());
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }
}
