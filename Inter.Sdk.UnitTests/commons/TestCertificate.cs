namespace Inter.Sdk.UnitTests;

using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

public static class TestCertificate
{
    public const string Password = "test-password";

    public static string CreatePfxFile(int validDays = 365)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest("CN=inter-sdk-unit-tests", rsa,
            HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        using var cert = request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(validDays));
        string path = Path.Combine(Path.GetTempPath(), $"inter-sdk-unit-{Guid.NewGuid():N}.pfx");
        File.WriteAllBytes(path, cert.Export(X509ContentType.Pfx, Password));
        return path;
    }
}
