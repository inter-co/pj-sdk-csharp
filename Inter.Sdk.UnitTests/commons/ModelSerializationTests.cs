namespace Inter.Sdk.UnitTests;

using System.Text.Json;
using Inter.Sdk;
using Xunit;

public class ModelSerializationTests
{
    [Fact]
    public void Balance_Deserializes_FromPortugueseFieldNames()
    {
        string json = """
            {"disponivel":1500.75,"bloqueadoCheque":10.5,"bloqueadoJudicialmente":2.25,
             "bloqueadoAdministrativo":1.10,"limite":5000}
            """;

        Balance balance = JsonSerializer.Deserialize<Balance>(json)!;

        Assert.Equal(1500.75m, balance.Available);
        Assert.Equal(10.5m, balance.CheckBlocked);
        Assert.Equal(2.25m, balance.JudiciallyBlocked);
        Assert.Equal(1.10m, balance.AdministrativelyBlocked);
        Assert.Equal(5000m, balance.Limit);
    }

    [Fact]
    public void GetTokenResponse_Deserializes_FromSnakeCaseFieldNames()
    {
        string json = """
            {"access_token":"abc123","token_type":"Bearer","expires_in":3600,"scope":"extrato.read"}
            """;

        GetTokenResponse token = JsonSerializer.Deserialize<GetTokenResponse>(json)!;

        Assert.Equal("abc123", token.AccessToken);
        Assert.Equal("Bearer", token.TokenType);
        Assert.Equal(3600, token.ExpiresIn);
        Assert.Equal("extrato.read", token.Scope);
    }

    [Fact]
    public void IncludeWebhookRequest_Serializes_WithCamelCaseFieldName()
    {
        var request = new IncludeWebhookRequest("https://example.com/hook");

        string json = JsonSerializer.Serialize(request);

        Assert.Contains("\"webhookUrl\":\"https://example.com/hook\"", json);
    }
}
