namespace Inter.Sdk.UnitTests;

using Inter.Sdk;
using Microsoft.Extensions.Logging;
using Xunit;

public class LoggingTests
{
    private sealed class CapturingLogger : ILogger
    {
        public List<(LogLevel Level, string Message)> Entries { get; } = new();
        public List<string> Messages => Entries.Select(e => e.Message).ToList();

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
            Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception)));
    }

    [Fact]
    public void Constructor_WithCustomLogger_RoutesLogsToIt()
    {
        var logger = new CapturingLogger();
        string pfxPath = TestCertificate.CreatePfxFile();

        _ = new InterSdk("SANDBOX", "id", "secret", pfxPath, TestCertificate.Password, logger);

        Assert.Contains(logger.Messages, m => m.Contains("inter-sdk-csharp"));
    }

    [Fact]
    public void LogInfo_FormatsWithStringFormatSemantics()
    {
        var logger = new CapturingLogger();
        string pfxPath = TestCertificate.CreatePfxFile();
        _ = new InterSdk("SANDBOX", "id", "secret", pfxPath, TestCertificate.Password, logger);

        InterSdk.LogInfo("REQUEST {0}", "{\"valor\":\"100.00\"}");

        Assert.Contains("REQUEST {\"valor\":\"100.00\"}", logger.Messages);
    }

    [Fact]
    public void LogDebug_EmitsAtDebugLevel()
    {
        var logger = new CapturingLogger();
        string pfxPath = TestCertificate.CreatePfxFile();
        _ = new InterSdk("SANDBOX", "id", "secret", pfxPath, TestCertificate.Password, logger);

        InterSdk.LogDebug("RESPONSE {0}", "{\"saldo\":1}");

        var entry = logger.Entries.Single(e => e.Message.StartsWith("RESPONSE"));
        Assert.Equal(LogLevel.Debug, entry.Level);
    }
}
