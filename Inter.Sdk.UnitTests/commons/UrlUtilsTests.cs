namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class UrlUtilsTests
{
    private static Config NewConfig() =>
        new Config(EnvironmentEnum.SANDBOX, "id", "secret", "cert.pfx", "pwd");

    [Fact]
    public void BuildUrl_WithoutBaseUrl_UsesEnvironmentUrl()
    {
        var config = NewConfig();
        Assert.Equal("https://cdpj-sandbox.partners.uatinter.co/banking/v2/saldo",
            UrlUtils.BuildUrl(config, "/banking/v2/saldo"));
    }

    [Fact]
    public void BuildUrl_WithBaseUrl_UsesOverride()
    {
        var config = NewConfig();
        config.BaseUrl = "http://localhost:9999";
        Assert.Equal("http://localhost:9999/banking/v2/saldo",
            UrlUtils.BuildUrl(config, "/banking/v2/saldo"));
    }
}
