using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.Kiota.Abstractions.Authentication;
using Microsoft.Kiota.Http.HttpClientLibrary;
using Microsoft.Kiota.Serialization.Json;
using Soenneker.Fred.OpenApiClient.Models;

namespace Soenneker.Fred.OpenApiClient.Tests;

public sealed class FredOpenApiClientTests
{
    [Test]
    public async Task KeepsVersionedQueriesDistinct()
    {
        using var adapter = new HttpClientRequestAdapter(new AnonymousAuthenticationProvider());
        var client = new FredOpenApiClient(adapter);
        var first = client.Fred.Series.Observations.ToGetRequestInformation(c => c.QueryParameters.SeriesId = "GNPCA").URI;
        var next = client.Fred.V2.Release.Observations.ToGetRequestInformation(c =>
        {
            c.QueryParameters.ReleaseId = 52;
            c.QueryParameters.NextCursor = "ABC,2025-01-01";
        }).URI;
        await Assert.That(first.PathAndQuery).IsEqualTo("/fred/series/observations?series_id=GNPCA");
        await Assert.That(next.AbsolutePath).IsEqualTo("/fred/v2/release/observations");
        await Assert.That(next.Query).Contains("release_id=52");
        await Assert.That(next.Query).Contains("next_cursor=ABC%2C2025-01-01");
    }

    [Test]
    public async Task PreservesMissingAndHighPrecisionObservationsOnTheLastPage()
    {
        using var json = JsonDocument.Parse("""
            {"has_more":false,"series":[{"observations":[{"value":"."},{"value":"0.12345678901234567890"}]}]}
            """);
        var result = new JsonParseNode(json.RootElement).GetObjectValue(FredV2ReleaseObservationsResponse.CreateFromDiscriminatorValue)!;
        await Assert.That(result.HasMore).IsFalse();
        await Assert.That(result.NextCursor).IsNull();
        var items = result.Series![0].Observations!;
        await Assert.That(items[0].Value).IsEqualTo(".");
        await Assert.That(items[1].Value).IsEqualTo("0.12345678901234567890");
    }
}

