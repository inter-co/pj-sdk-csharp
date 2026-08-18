namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class SmokeTests
{
    [Fact]
    public void GetVersion_ReturnsSdkName()
    {
        Assert.Contains("inter-sdk-csharp", InterSdk.GetVersion());
    }
}
