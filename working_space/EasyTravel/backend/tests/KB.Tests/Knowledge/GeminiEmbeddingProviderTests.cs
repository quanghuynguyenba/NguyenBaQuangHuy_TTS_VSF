using System.Net;
using System.Text;
using KB.Application.Knowledge;
using KB.Infrastructure.Knowledge;
using Microsoft.Extensions.Options;
using Xunit;

namespace KB.Tests.Knowledge;

public sealed class GeminiEmbeddingProviderTests
{
    [Fact]
    public async Task Query_sends_api_key_in_header_not_url()
    {
        HttpRequestMessage? captured = null;
        using var handler = new StubHandler(req =>
        {
            captured = req;
            var values = string.Join(',', Enumerable.Repeat("0.1", EmbeddingOptions.Dimensions));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    $"{{\"embedding\":{{\"values\":[{values}]}}}}",
                    Encoding.UTF8,
                    "application/json"),
            };
        });
        using var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://generativelanguage.googleapis.com/v1beta/"),
        };
        var provider = new GeminiEmbeddingProvider(
            client,
            Options.Create(new EmbeddingOptions
            {
                Provider = "gemini",
                ApiKey = "test-embed-key",
                Model = "gemini-embedding-001",
            }));

        var vector = await provider.EmbedQueryAsync("Văn Miếu", CancellationToken.None);

        Assert.Equal(EmbeddingOptions.Dimensions, vector.Values.Count);
        Assert.NotNull(captured);
        Assert.DoesNotContain("test-embed-key", captured!.RequestUri!.ToString(), StringComparison.Ordinal);
        Assert.True(captured.Headers.TryGetValues("x-goog-api-key", out var keys));
        Assert.Equal("test-embed-key", Assert.Single(keys));
        Assert.Contains(":embedContent", captured.RequestUri.AbsolutePath, StringComparison.Ordinal);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> handler) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(handler(request));
    }
}
