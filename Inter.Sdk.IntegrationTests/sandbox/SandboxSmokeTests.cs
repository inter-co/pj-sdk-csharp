namespace Inter.Sdk.IntegrationTests;

using Inter.Sdk;
using Xunit;

[Collection("sandbox")]
public class SandboxSmokeTests
{
    [SandboxFact]
    public void RetrieveBalance_AgainstRealSandbox_Succeeds()
    {
        TestStatics.ResetTokenCache();

        var sdk = new InterSdk("SANDBOX",
            Environment.GetEnvironmentVariable("INTER_CLIENT_ID")!,
            Environment.GetEnvironmentVariable("INTER_CLIENT_SECRET")!,
            Environment.GetEnvironmentVariable("INTER_CERT_PATH")!,
            Environment.GetEnvironmentVariable("INTER_CERT_PASSWORD")!);

        Balance balance = sdk.Banking().RetrieveBalance(null);

        Assert.True(balance.Available >= 0);
    }
}
