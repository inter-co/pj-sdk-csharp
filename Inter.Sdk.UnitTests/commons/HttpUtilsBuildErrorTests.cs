namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class HttpUtilsBuildErrorTests
{
    [Fact]
    public void BuildError_WithJsonBody_ParsesErrorFields()
    {
        string json = """
            {"title":"Bad Request","detail":"Campo inválido","timestamp":"2026-08-17T10:00:00Z",
             "violacoes":[{"razao":"obrigatório","propriedade":"valorNominal","valor":""}]}
            """;

        Error error = HttpUtils.buildError("erro http", json);

        Assert.Equal("Bad Request", error.Title);
        Assert.Equal("Campo inválido", error.Detail);
        Assert.Equal("2026-08-17T10:00:00Z", error.Timestamp);
        Violation violation = Assert.Single(error.Violations);
        Assert.Equal("obrigatório", violation.Reason);
        Assert.Equal("valorNominal", violation.Property);
        Assert.Equal("", violation.Value);
    }

    [Fact]
    public void BuildError_WithEmptyBody_FallsBackToGenericError()
    {
        Error error = HttpUtils.buildError("mensagem do erro", "");

        Assert.Equal("Error", error.Title);
        Assert.Equal("mensagem do erro", error.Detail);
    }

    [Fact]
    public void BuildError_WithNullBody_FallsBackToGenericError()
    {
        Error error = HttpUtils.buildError("mensagem do erro", null!);

        Assert.Equal("Error", error.Title);
        Assert.Equal("mensagem do erro", error.Detail);
    }
}
