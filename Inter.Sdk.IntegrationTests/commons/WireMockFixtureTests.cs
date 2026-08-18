namespace Inter.Sdk.IntegrationTests;

using Xunit;

public class WireMockFixtureTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public WireMockFixtureTests(WireMockFixture fixture) => _fixture = fixture;

    [Fact]
    public void Fixture_StartsServer_AndBuildsSdk()
    {
        Assert.NotNull(_fixture.Server.Url);
        Assert.StartsWith("http://", _fixture.Server.Url);
        Assert.NotNull(_fixture.Sdk);
    }
}
