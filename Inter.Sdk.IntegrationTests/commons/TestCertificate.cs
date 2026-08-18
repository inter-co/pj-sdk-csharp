namespace Inter.Sdk.IntegrationTests;

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

public static class TestCertificate
{
    public const string Password = "test-password";

    public static string CreatePfxFile()
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=inter-sdk-tests", rsa,
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        string path = Path.Combine(Path.GetTempPath(), $"inter-sdk-test-{Guid.NewGuid():N}.pfx");
        File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, Password));
        return path;
    }
}
