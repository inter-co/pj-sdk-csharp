namespace Inter.Sdk.IntegrationTests;

using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

public class WireMockFixture : IDisposable
{
    public WireMockServer Server { get; }
    public InterSdk Sdk { get; }
    private readonly string _pfxPath;

    public WireMockFixture()
    {
        TestStatics.ResetTokenCache();
        Server = WireMockServer.Start();
        _pfxPath = TestCertificate.CreatePfxFile();
        Sdk = new InterSdk("SANDBOX", "test-client-id", "test-client-secret",
            _pfxPath, TestCertificate.Password);
        Sdk.SetBaseUrl(Server.Url!);
        StubToken();
    }

    public void ResetMappings()
    {
        Server.Reset();
        StubToken();
    }

    private void StubToken()
    {
        Server.Given(Request.Create().WithPath("/oauth/v2/token").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    access_token = "test-token",
                    token_type = "Bearer",
                    expires_in = 3600,
                    scope = "all"
                }));
    }

    public void Dispose()
    {
        Server.Stop();
        Server.Dispose();
        File.Delete(_pfxPath);
    }
}
