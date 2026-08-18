namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class ConfigTests
{
    [Fact]
    public void Constructor_AssignsAllFields()
    {
        var config = new Config(EnvironmentEnum.PRODUCTION, "meu-id", "meu-secret",
            "/caminho/cert.pfx", "senha");

        Assert.Equal(EnvironmentEnum.PRODUCTION, config.Environment);
        Assert.Equal("meu-id", config.ClientId);
        Assert.Equal("meu-secret", config.ClientSecret);
        Assert.Equal("/caminho/cert.pfx", config.Certificate);
        Assert.Equal("senha", config.Password);
    }

    [Fact]
    public void Defaults_AreUnset()
    {
        var config = new Config(EnvironmentEnum.SANDBOX, "id", "secret", "cert", "pwd");

        Assert.Null(config.BaseUrl);
        Assert.Null(config.Account);
        Assert.False(config.Debug);
        Assert.False(config.RateLimitControl);
    }
}
