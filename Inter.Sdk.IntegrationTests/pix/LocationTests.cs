namespace Inter.Sdk.IntegrationTests;

using System.Linq;
using System.Text.Json;
using Inter.Sdk;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using Xunit;

public class LocationTests : IClassFixture<WireMockFixture>
{
    private readonly WireMockFixture _fixture;

    public LocationTests(WireMockFixture fixture)
    {
        _fixture = fixture;
        _fixture.ResetMappings();
    }

    [Fact]
    public void IncludeLocation_SendsPostWithTipoCobBody_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/loc").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    id = 7716,
                    tipoCob = "cob",
                    location = "pix.example.com/qr/v2/loc/7716",
                    criacao = "2024-03-01T08:00:00Z"
                }));

        Location location = _fixture.Sdk.Pix().IncludeLocation("cob");

        Assert.Equal(7716, location.Id);
        Assert.Equal("cob", location.BillingType);
        Assert.Equal("pix.example.com/qr/v2/loc/7716", location.LocationValue);
        Assert.NotNull(location.CreationDate);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/loc");
        Assert.Equal("POST", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());

        using var sentBody = JsonDocument.Parse(entry.RequestMessage.Body!);
        Assert.Equal("cob", sentBody.RootElement.GetProperty("tipoCob").GetString());
    }

    [Fact]
    public void RetrieveLocation_SendsGetWithIdInPath_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/loc/7717").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    id = 7717,
                    tipoCob = "cobv",
                    location = "pix.example.com/qr/v2/loc/7717",
                    criacao = "2024-03-02T09:15:00Z",
                    txid = "txid-loc-7717"
                }));

        Location location = _fixture.Sdk.Pix().RetrieveLocation("7717");

        Assert.Equal(7717, location.Id);
        Assert.Equal("cobv", location.BillingType);
        Assert.Equal("txid-loc-7717", location.Txid);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/loc/7717");
        Assert.Equal("GET", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }

    [Fact]
    public void RetrieveLocationsListPage_SendsPaginationAndFilterQueryParams_AndDeserializesPage()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/loc").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        inicio = "2024-03-01",
                        fim = "2024-03-31",
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 10,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 1
                        }
                    },
                    loc = new[]
                    {
                        new
                        {
                            id = 7718,
                            tipoCob = "cob",
                            location = "pix.example.com/qr/v2/loc/7718",
                            criacao = "2024-03-05T10:00:00Z"
                        }
                    }
                }));

        var filter = new RetrieveLocationFilter { TxIdPresent = true, BillingType = "cob" };
        LocationPage page = _fixture.Sdk.Pix()
            .RetrieveLocationsListPage("2024-03-01", "2024-03-31", 0, 10, filter);

        Assert.Equal(1, page.TotalPages);
        Assert.Single(page.Locations);
        Assert.Equal(7718, page.Locations[0].Id);
        Assert.Equal("cob", page.Locations[0].BillingType);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/loc");
        Assert.Equal("GET", entry.RequestMessage.Method);
        Assert.Equal("2024-03-01", entry.RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2024-03-31", entry.RequestMessage.Query!["fim"].Single());
        Assert.Equal("0", entry.RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("10", entry.RequestMessage.Query!["paginacao.itensPorPagina"].Single());
        Assert.Equal("True", entry.RequestMessage.Query!["txIdPresente"].Single());
        Assert.Equal("cob", entry.RequestMessage.Query!["tipoCob"].Single());
    }

    [Fact]
    public void RetrieveLocationsListInRange_SinglePage_ReturnsAllItems()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/loc").UsingGet())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    parametros = new
                    {
                        inicio = "2024-04-01",
                        fim = "2024-04-30",
                        paginacao = new
                        {
                            paginaAtual = 0,
                            itensPorPagina = 100,
                            quantidadeDePaginas = 1,
                            quantidadeTotalDeItens = 2
                        }
                    },
                    loc = new[]
                    {
                        new { id = 8001, tipoCob = "cob", location = "pix.example.com/qr/v2/loc/8001" },
                        new { id = 8002, tipoCob = "cobv", location = "pix.example.com/qr/v2/loc/8002" }
                    }
                }));

        var locations = _fixture.Sdk.Pix().RetrieveLocationsListInRange("2024-04-01", "2024-04-30", null);

        Assert.Equal(2, locations.Count);
        Assert.Equal(8001, locations[0].Id);
        Assert.Equal("cobv", locations[1].BillingType);

        var entries = _fixture.Server.LogEntries
            .Where(e => e.RequestMessage.Path == "/pix/v2/loc").ToList();
        Assert.Single(entries);
        Assert.Equal("0", entries[0].RequestMessage.Query!["paginacao.paginaAtual"].Single());
        Assert.Equal("2024-04-01", entries[0].RequestMessage.Query!["inicio"].Single());
        Assert.Equal("2024-04-30", entries[0].RequestMessage.Query!["fim"].Single());
    }

    [Fact]
    public void UnlinkLocation_SendsDeleteToTxidPath_AndDeserializesResponse()
    {
        _fixture.Server.Given(Request.Create()
                .WithPath("/pix/v2/loc/7719/txid").UsingDelete())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithBodyAsJson(new
                {
                    id = 7719,
                    tipoCob = "cob",
                    location = "pix.example.com/qr/v2/loc/7719",
                    criacao = "2024-03-10T11:30:00Z"
                }));

        Location location = _fixture.Sdk.Pix().UnlinkLocation("7719");

        Assert.Equal(7719, location.Id);
        Assert.Equal("cob", location.BillingType);
        Assert.Null(location.Txid);

        var entry = _fixture.Server.LogEntries
            .Single(e => e.RequestMessage.Path == "/pix/v2/loc/7719/txid");
        Assert.Equal("DELETE", entry.RequestMessage.Method);
        Assert.Equal("Bearer test-token",
            entry.RequestMessage.Headers!["Authorization"].Single());
    }
}
