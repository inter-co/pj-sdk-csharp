namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class SdkExceptionTests
{
    [Fact]
    public void Constructor_StoresMessageAndError()
    {
        var error = new Error { Title = "Não encontrado", Detail = "Recurso inexistente" };

        var exception = new SdkException("falha na chamada", error);

        Assert.Equal("falha na chamada", exception.Message);
        Assert.Same(error, exception.Error);
    }
}
