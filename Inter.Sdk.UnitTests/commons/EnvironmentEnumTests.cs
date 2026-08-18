namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class EnvironmentEnumTests
{
    [Theory]
    [InlineData(EnvironmentEnum.PRODUCTION, "PRODUCTION")]
    [InlineData(EnvironmentEnum.UAT, "UAT")]
    [InlineData(EnvironmentEnum.SANDBOX, "SANDBOX")]
    public void GetLabel_ReturnsEnvironmentName(EnvironmentEnum environment, string expected)
    {
        Assert.Equal(expected, environment.GetLabel());
    }

    [Theory]
    [InlineData(EnvironmentEnum.PRODUCTION, "https://cdpj.partners.bancointer.com.br")]
    [InlineData(EnvironmentEnum.UAT, "https://cdpj.partners.uatbi.com.br")]
    [InlineData(EnvironmentEnum.SANDBOX, "https://cdpj-sandbox.partners.uatinter.co")]
    public void GetUrlBase_ReturnsEnvironmentUrl(EnvironmentEnum environment, string expected)
    {
        Assert.Equal(expected, environment.GetUrlBase());
    }

    [Fact]
    public void GetLabel_InvalidValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((EnvironmentEnum)99).GetLabel());
    }

    [Fact]
    public void GetUrlBase_InvalidValue_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ((EnvironmentEnum)99).GetUrlBase());
    }
}
