namespace Inter.Sdk;

using System.IO;
using System.Text;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;

public class HttpUtils {
    public static string LastUrl;
    public static string LastRequest;

    public static string CallVerb(Config config, string url, string scope, string message, string body, string verb) {
        LastUrl = url;
        LastRequest = body;
        X509Certificate2Collection certificates = new X509Certificate2Collection();
        certificates.Import(config.Certificate, config.Password, X509KeyStorageFlags.PersistKeySet);
        string token = TokenUtils.GetToken(config, scope, certificates);

        InterSdk.LogInfo("{0} {1}", verb, url);
        HttpClient client = InterHttpClientFactory.Get(config, certificates);

        var request = new HttpRequestMessage(new HttpMethod(verb), url);
        request.Headers.TryAddWithoutValidation("Authorization", "Bearer " + token);
        if (config.Account != null && !config.Account.Equals("")) {
            request.Headers.TryAddWithoutValidation("x-conta-corrente", config.Account);
        }
        request.Headers.TryAddWithoutValidation("x-inter-sdk", "csharp");
        request.Headers.TryAddWithoutValidation("x-inter-sdk-version", "2.0.0");

        if (body != null && !body.Equals("")) {
            InterSdk.LogDebug("REQUEST {0}", body);
            request.Content = new StringContent(body, Encoding.UTF8, "application/json");
        }

        HttpResponseMessage resp = client.Send(request);
        if (resp.StatusCode == HttpStatusCode.TooManyRequests && config.RateLimitControl) {
            Thread.Sleep(60000);
            return CallVerb(config, url, scope, message, body, verb);
        }

        string jsonResponse = "";
        using (System.IO.Stream s = resp.Content.ReadAsStream()) {
            using (System.IO.StreamReader sr = new System.IO.StreamReader(s)) {
                jsonResponse = sr.ReadToEnd();
                InterSdk.LogDebug("RESPONSE {0}", jsonResponse);
            }
        }
        if (!resp.IsSuccessStatusCode) {
            string err = string.Format("The remote server returned an error: ({0}) {1}.",
                (int) resp.StatusCode, resp.ReasonPhrase);
            Error error = buildError(err, jsonResponse);
            throw new SdkException(err, error);
        }
        return jsonResponse;
    }

    public static Error buildError(string err, string jsonResponse) {
        if (!string.IsNullOrEmpty(jsonResponse)) {
            return JsonSerializer.Deserialize<Error>(jsonResponse)!;
        } else {
            return new Error{
                Title = "Error",
                Detail = err,
            };
        }
    }
    public static string CallGet(Config config, string url, string scope, string message) {
        return CallVerb(config, url, scope, message, null, "GET");
    }

    public static string CallPost(Config config, string url, string scope, string message, string body) {
        return CallVerb(config, url, scope, message, body, "POST");
    }

    public static string CallPut(Config config, string url, string scope, string message, string body) {
        return CallVerb(config, url, scope, message, body, "PUT");
    }

    public static string CallPatch(Config config, string url, string scope, string message, string body) {
        return CallVerb(config, url, scope, message, body, "PATCH");
    }

    public static string CallDelete(Config config, string url, string scope, string message) {
        return CallVerb(config, url, scope, message, null, "DELETE");
    }

}
