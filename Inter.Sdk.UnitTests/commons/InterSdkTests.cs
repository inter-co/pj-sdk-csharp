namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Xunit;

public class InterSdkTests
{
    private static InterSdk NewSdk(int certValidDays = 365)
    {
        string pfxPath = TestCertificate.CreatePfxFile(certValidDays);
        return new InterSdk("SANDBOX", "id", "secret", pfxPath, TestCertificate.Password);
    }

    [Fact]
    public void GetVersion_ContainsSdkName()
    {
        Assert.Contains("inter-sdk-csharp", InterSdk.GetVersion());
    }

    [Fact]
    public void Constructor_WithValidCertificate_HasNoWarnings()
    {
        var sdk = NewSdk(certValidDays: 365);

        Assert.Empty(sdk.ListaAvisos());
    }

    [Fact]
    public void Constructor_WithNearExpiryCertificate_AddsWarning()
    {
        var sdk = NewSdk(certValidDays: 10);

        string warning = Assert.Single(sdk.ListaAvisos());
        Assert.Contains("expire", warning);
    }

    [Fact]
    public void SetAccount_IsReadableBack()
    {
        var sdk = NewSdk();

        sdk.SetAccount("12345-6");

        Assert.Equal("12345-6", sdk.GetAccount());
    }

    [Fact]
    public void SetRateLimitControl_IsReadableBack()
    {
        var sdk = NewSdk();

        sdk.SetRateLimitControl(true);

        Assert.True(sdk.IsControleRateLimit());
    }

    [Fact]
    public void Banking_Billing_Pix_ReturnSameInstanceOnEveryCall()
    {
        var sdk = NewSdk();

        Assert.Same(sdk.Banking(), sdk.Banking());
        Assert.Same(sdk.Billing(), sdk.Billing());
        Assert.Same(sdk.Pix(), sdk.Pix());
    }
}
