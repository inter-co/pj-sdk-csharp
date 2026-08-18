using System.Security.Cryptography.X509Certificates;
using Microsoft.Extensions.Logging;

namespace Inter.Sdk;

public class InterSdk {
    private Config config;
    List<string> Warnings;
    private BankingSdk banking;
    private BillingSdk billing;
    private PixSdk pix;
    private static ILogger log;

    public static string GetVersion() {
        return "inter-sdk-csharp v2.0.0";
    }

    public InterSdk(string environment, string clientId, string clientSecret, string certificate, string certificatePassword)
        : this(environment, clientId, clientSecret, certificate, certificatePassword, null) {
    }

    /// <summary>
    /// Builds the SDK with a custom logger. When logger is null, the SDK keeps
    /// its historical behavior: a logs/inter-sdk-{DayOfWeek}.log file. Any
    /// provider (Serilog/Loki, OpenTelemetry, console, ...) can be plugged in
    /// to export the logs.
    /// </summary>
    public InterSdk(string environment, string clientId, string clientSecret, string certificate, string certificatePassword, ILogger? logger) {
        config = new Config((EnvironmentEnum)Enum.Parse(typeof(EnvironmentEnum), environment), clientId, clientSecret, certificate, certificatePassword);
        Warnings = new List<string>();
        log = logger ?? new InterFileLogger();
        InterSdk.LogInfo("{0}", GetVersion());
        DateTime notAfter = DateTime.Now;
        bool ok = CheckCertificate(certificate, certificatePassword, ref notAfter);
        if (!ok) {
            Warnings.Add(String.Format("Certificate near do expire. Less then {0} days. Expire in {1}.", Constants.DAYS_TO_EXPIRE, notAfter));
        }
    }

    /// <summary>
    /// Enables Debug-level entries (request/response bodies) on the default
    /// file logger. With a custom ILogger, filtering is controlled by the
    /// consumer's provider ("Logging:LogLevel") and this flag has no effect.
    /// </summary>
    public void SetDebug(bool debug) {
        config.Debug = debug;
        if (log is InterFileLogger fileLogger) {
            fileLogger.DebugEnabled = debug;
        }
    }

    public void SetEnvironment(string ambiente) {
        config.Environment = EnvironmentEnum.UAT;
    }

    public void SetAccount(string contaCorrente) {
        config.Account = contaCorrente;
    }

    public string GetAccount() {
        return config.Account;
    }

    public void SetRateLimitControl(bool controle) {
        config.RateLimitControl = controle;
    }

    public void SetBaseUrl(string baseUrl) {
        config.BaseUrl = baseUrl;
    }

    public bool IsControleRateLimit() {
        return config.RateLimitControl;
    }

    public BillingSdk Billing() {
        if (billing == null) {
            billing = new BillingSdk(config);
        }
        return billing;
    }

    public BankingSdk Banking() {
        if (banking == null) {
            banking = new BankingSdk(config);
        }
        return banking;
    }

    public PixSdk Pix() {
        if (pix == null) {
            pix = new PixSdk(config);
        }
        return pix;
    }

    public List<string> ListaAvisos() {
        return Warnings;
    }

    public static void LogInfo(string format, params string[] prms) {
        string text = string.Format(format, prms);
        // Content goes as an argument, never as the template: JSON bodies
        // contain braces that would break ILogger message-template parsing.
        log?.LogInformation("{Message}", text);
    }

    public static void LogDebug(string format, params string[] prms) {
        string text = string.Format(format, prms);
        log?.LogDebug("{Message}", text);
    }

    private bool CheckCertificate(string certificado, string senha, ref DateTime notAfter) {
        X509Certificate2Collection certificates = new X509Certificate2Collection();
        certificates.Import(certificado, senha, X509KeyStorageFlags.PersistKeySet);
        X509Certificate2 cert = certificates[0];
        TimeSpan diff = cert.NotAfter.Subtract(DateTime.Now);
        if (diff.Days < Constants.DAYS_TO_EXPIRE) {
            notAfter = cert.NotAfter;
            return false;
        }
        return true;
    }
}
