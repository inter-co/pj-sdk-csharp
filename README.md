# Inter SDK for C#

C# SDK for integrating with [Banco Inter](https://developers.inter.co/) APIs: banking, billing (boleto) and Pix.

## Requirements

- .NET 8.0 or .NET 10.0 (the library multi-targets `net8.0;net10.0`)
- An Inter account with API access, client credentials and an mTLS certificate (PFX). See [where to obtain the certificate](https://developers.bancointer.com.br/v4/docs/onde-obter-o-certificado).

## Project structure

| Project | Description |
|---|---|
| `Inter.Sdk` | The SDK itself (banking, billing, pix, commons) |
| `Inter.Sdk.UnitTests` | Pure unit tests (no network) — xUnit |
| `Inter.Sdk.IntegrationTests` | End-to-end tests against a local WireMock server, plus an optional suite against the real sandbox — xUnit + WireMock.Net |
| `Inter.Sdk.FunctionalTests` | Interactive console tool for manual smoke testing against SANDBOX/PRODUCTION |

## Installation

```bash
dotnet add package Inter.Sdk
```

Releases are published to NuGet automatically when a `v*` tag is pushed (see `.github/workflows/publish.yml`; requires the `NUGET_API_KEY` repository secret).

## Quick start

```csharp
using Inter.Sdk;

var sdk = new InterSdk(
    "SANDBOX",               // PRODUCTION | UAT | SANDBOX
    "your-client-id",
    "your-client-secret",
    "/path/to/certificate.pfx",
    "certificate-password");

Balance balance = sdk.Banking().RetrieveBalance(null);
Console.WriteLine(balance.Available);
```

Facades: `sdk.Banking()`, `sdk.Billing()`, `sdk.Pix()`.

### Configuration

```csharp
sdk.SetAccount("12345-6");       // current account (x-conta-corrente header)
sdk.SetRateLimitControl(true);   // wait and retry on HTTP 429
sdk.SetBaseUrl("http://...");    // optional base URL override (tests, proxies)
```

## Logging

The SDK logs through [`Microsoft.Extensions.Logging`](https://learn.microsoft.com/dotnet/core/extensions/logging). Inject any `ILogger` to route logs to your provider (console, Serilog, Grafana Loki, OpenTelemetry, ...):

```csharp
var logger = loggerFactory.CreateLogger("InterSdk");
var sdk = new InterSdk("PRODUCTION", clientId, clientSecret, certPath, certPwd, logger);
```

Verbosity is then controlled by the consumer's configuration (e.g. `appsettings.json`):

```json
{
  "Logging": {
    "LogLevel": {
      "InterSdk": "Information"   // "Debug" also logs request/response bodies
    }
  }
}
```

Without an injected logger, the SDK keeps its historical behavior: a file at `logs/inter-sdk-{DayOfWeek}.log` with weekly rotation. In that mode, `sdk.SetDebug(true)` enables debug-level entries (request/response bodies).

Successful token responses are never logged (they contain the access token).

## Running the tests

```bash
# Unit tests (no credentials, no network)
dotnet test Inter.Sdk.UnitTests

# Integration tests against local WireMock (no credentials, no network)
dotnet test Inter.Sdk.IntegrationTests
```

The sandbox suite inside the integration project runs only when real credentials are present, and is skipped otherwise:

```bash
export INTER_CERT_PATH=/path/to/certificate.pfx
export INTER_CERT_PASSWORD=...
export INTER_CLIENT_ID=...
export INTER_CLIENT_SECRET=...
dotnet test Inter.Sdk.IntegrationTests
```

## Manual smoke testing

```bash
dotnet run --project Inter.Sdk.FunctionalTests
```

An interactive menu asks for the environment and credentials, then lets you execute real operations (billing, banking, Pix) against the chosen environment.
