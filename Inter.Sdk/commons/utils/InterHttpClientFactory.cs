namespace Inter.Sdk;

using System.Collections.Concurrent;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;

internal static class InterHttpClientFactory
{
    private static readonly ConcurrentDictionary<string, HttpClient> Clients = new();

    internal static HttpClient Get(Config config, X509Certificate2Collection certificates)
    {
        string key = config.Certificate + "|" + (config.BaseUrl ?? config.Environment.GetLabel());
        return Clients.GetOrAdd(key, _ =>
        {
            var handler = new SocketsHttpHandler
            {
                PooledConnectionLifetime = TimeSpan.FromMinutes(5)
            };
            handler.SslOptions.ClientCertificates = certificates;
            return new HttpClient(handler);
        });
    }
}
