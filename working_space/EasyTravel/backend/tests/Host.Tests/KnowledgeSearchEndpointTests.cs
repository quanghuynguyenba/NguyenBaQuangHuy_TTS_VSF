using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using KB;
using KB.Application.Import;
using KB.Application.Knowledge;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Shared.Kernel.Security;
using Xunit;

namespace Host.Tests;

public sealed class KnowledgeSearchEndpointTests(EasyTravelApiFactory factory)
    : IClassFixture<EasyTravelApiFactory>
{
    private static string FindDatasetDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "data", "kb", "hanoi");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate data/kb/hanoi directory.");
    }

    [Fact]
    public async Task Search_requires_token_and_returns_name_matched_place_after_index()
    {
        await KBModule.ApplyMigrationsAsync(factory.Services);

        using (var scope = factory.Services.CreateScope())
        {
            var importHandler = scope.ServiceProvider.GetRequiredService<ImportKbDatasetHandler>();
            var importResult = await importHandler.HandleAsync(FindDatasetDir(), CancellationToken.None);
            Assert.True(importResult.IsSuccess);

            var indexHandler = scope.ServiceProvider.GetRequiredService<IndexKnowledgeHandler>();
            var index1 = await indexHandler.HandleAsync(CancellationToken.None);
            Assert.True(index1.IsSuccess);
            Assert.True(index1.Value.Embedded >= 42);

            var index2 = await indexHandler.HandleAsync(CancellationToken.None);
            Assert.True(index2.IsSuccess);
            Assert.Equal(0, index2.Value.Embedded);
            Assert.Equal(0, index2.Value.Deleted);
        }

        using var searchFactory = factory.WithWebHostBuilder(builder =>
            builder.UseSetting("KB:Search:MinScore", "0.2"));
        var client = searchFactory.CreateClient();
        var unauth = await client.PostAsJsonAsync("/internal/kb/search", new { query = "Văn Miếu", topK = 5 });
        Assert.Equal(HttpStatusCode.Unauthorized, unauth.StatusCode);

        using var badReq = new HttpRequestMessage(HttpMethod.Post, "/internal/kb/search")
        {
            Content = JsonContent.Create(new { query = "Văn Miếu", topK = 0 }),
        };
        badReq.Headers.Add(InternalAccess.HeaderName, "test-internal-token");
        var bad = await client.SendAsync(badReq);
        Assert.Equal(HttpStatusCode.BadRequest, bad.StatusCode);

        using var req = new HttpRequestMessage(HttpMethod.Post, "/internal/kb/search")
        {
            Content = JsonContent.Create(new { query = "Văn Miếu mở cửa mấy giờ?", topK = 5 }),
        };
        req.Headers.Add(InternalAccess.HeaderName, "test-internal-token");
        var resp = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync());
        var results = doc.RootElement.GetProperty("results");
        Assert.True(results.GetArrayLength() > 0);
        Assert.Equal("van-mieu-quoc-tu-giam", results[0].GetProperty("placeSlug").GetString());
        Assert.Equal("unverified", results[0].GetProperty("verificationStatus").GetString());
    }

    [Fact]
    public async Task Search_rejects_empty_query_and_overlong_query()
    {
        var client = factory.CreateClient();

        using var emptyReq = new HttpRequestMessage(HttpMethod.Post, "/internal/kb/search")
        {
            Content = JsonContent.Create(new { query = "  ", topK = 5 }),
        };
        emptyReq.Headers.Add(InternalAccess.HeaderName, "test-internal-token");
        var empty = await client.SendAsync(emptyReq);
        Assert.Equal(HttpStatusCode.BadRequest, empty.StatusCode);
        using var emptyDoc = JsonDocument.Parse(await empty.Content.ReadAsStringAsync());
        Assert.Equal("INVALID_INPUT", emptyDoc.RootElement.GetProperty("code").GetString());

        using var longReq = new HttpRequestMessage(HttpMethod.Post, "/internal/kb/search")
        {
            Content = JsonContent.Create(new { query = new string('a', 501), topK = 5 }),
        };
        longReq.Headers.Add(InternalAccess.HeaderName, "test-internal-token");
        var tooLong = await client.SendAsync(longReq);
        Assert.Equal(HttpStatusCode.BadRequest, tooLong.StatusCode);
    }
}
