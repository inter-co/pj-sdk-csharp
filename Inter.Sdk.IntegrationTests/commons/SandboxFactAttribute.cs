namespace Inter.Sdk.IntegrationTests;

using Xunit;

public sealed class SandboxFactAttribute : FactAttribute
{
    private static readonly string[] RequiredVars =
    {
        "INTER_CERT_PATH", "INTER_CERT_PASSWORD", "INTER_CLIENT_ID", "INTER_CLIENT_SECRET"
    };

    public SandboxFactAttribute()
    {
        var missing = RequiredVars
            .Where(v => string.IsNullOrEmpty(Environment.GetEnvironmentVariable(v)))
            .ToArray();
        if (missing.Length > 0)
        {
            Skip = $"Sandbox credentials missing: {string.Join(", ", missing)}";
        }
    }
}
