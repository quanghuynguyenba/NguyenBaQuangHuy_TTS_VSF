using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using KB.Application.Knowledge;
using KB.Domain.Knowledge;
using Microsoft.Extensions.Options;

namespace KB.Infrastructure.Knowledge;

public sealed class GeminiEmbeddingProvider(
    HttpClient httpClient,
    IOptions<EmbeddingOptions> options) : IEmbeddingProvider
{
    public const string HttpClientName = "kb-embedding";
    private readonly EmbeddingOptions _options = options.Value;

    public string Model => _options.Model;

    public async Task<IReadOnlyList<EmbeddingVector>> EmbedDocumentsAsync(
        IReadOnlyList<string> texts,
        CancellationToken ct)
    {
        if (texts.Count == 0)
        {
            return [];
        }

        var modelPath = $"models/{_options.Model}";
        var payload = new BatchEmbedRequest(
            texts.Select(t => new EmbedContentRequest(
                modelPath,
                new ContentPayload([new TextPart(t)]),
                "RETRIEVAL_DOCUMENT",
                EmbeddingOptions.Dimensions)).ToArray());

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{modelPath}:batchEmbedContents")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey);

        using var response = await SendAsync(request, ct);
        BatchEmbedResponse? body;
        try
        {
            body = await response.Content.ReadFromJsonAsync<BatchEmbedResponse>(cancellationToken: ct);
        }
        catch (JsonException)
        {
            throw new EmbeddingProviderException(isTransient: true, (int)response.StatusCode);
        }

        if (body?.Embeddings is null || body.Embeddings.Count != texts.Count)
        {
            throw new EmbeddingProviderException(isTransient: false, (int)response.StatusCode);
        }

        var vectors = new List<EmbeddingVector>(texts.Count);
        foreach (var item in body.Embeddings)
        {
            var created = EmbeddingVector.Create(item.Values ?? [], EmbeddingOptions.Dimensions);
            if (!created.IsSuccess)
            {
                throw new EmbeddingProviderException(isTransient: false, (int)response.StatusCode);
            }

            vectors.Add(created.Value);
        }

        return vectors;
    }

    public async Task<EmbeddingVector> EmbedQueryAsync(string text, CancellationToken ct)
    {
        var modelPath = $"models/{_options.Model}";
        var payload = new EmbedContentRequest(
            modelPath,
            new ContentPayload([new TextPart(text)]),
            "RETRIEVAL_QUERY",
            EmbeddingOptions.Dimensions);

        using var request = new HttpRequestMessage(HttpMethod.Post, $"{modelPath}:embedContent")
        {
            Content = JsonContent.Create(payload),
        };
        request.Headers.TryAddWithoutValidation("x-goog-api-key", _options.ApiKey);

        using var response = await SendAsync(request, ct);
        SingleEmbedResponse? body;
        try
        {
            body = await response.Content.ReadFromJsonAsync<SingleEmbedResponse>(cancellationToken: ct);
        }
        catch (JsonException)
        {
            throw new EmbeddingProviderException(isTransient: true, (int)response.StatusCode);
        }

        var created = EmbeddingVector.Create(body?.Embedding?.Values ?? [], EmbeddingOptions.Dimensions);
        if (!created.IsSuccess)
        {
            throw new EmbeddingProviderException(isTransient: false, (int)response.StatusCode);
        }

        return created.Value;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
    {
        HttpResponseMessage response;
        try
        {
            response = await httpClient.SendAsync(request, ct);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new EmbeddingProviderException(isTransient: true);
        }

        if (!response.IsSuccessStatusCode)
        {
            var code = response.StatusCode;
            response.Dispose();
            var isTransient = code == HttpStatusCode.TooManyRequests || (int)code >= 500;
            throw new EmbeddingProviderException(isTransient, (int)code);
        }

        return response;
    }

    private sealed record BatchEmbedRequest([property: JsonPropertyName("requests")] IReadOnlyList<EmbedContentRequest> Requests);

    private sealed record EmbedContentRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("content")] ContentPayload Content,
        [property: JsonPropertyName("taskType")] string TaskType,
        [property: JsonPropertyName("outputDimensionality")] int OutputDimensionality);

    private sealed record ContentPayload([property: JsonPropertyName("parts")] IReadOnlyList<TextPart> Parts);

    private sealed record TextPart([property: JsonPropertyName("text")] string Text);

    private sealed record BatchEmbedResponse([property: JsonPropertyName("embeddings")] IReadOnlyList<EmbeddingValues>? Embeddings);

    private sealed record SingleEmbedResponse([property: JsonPropertyName("embedding")] EmbeddingValues? Embedding);

    private sealed record EmbeddingValues([property: JsonPropertyName("values")] float[]? Values);
}

public sealed class FakeEmbeddingProvider : IEmbeddingProvider
{
    public const string ModelName = "fake-hash-768";

    public string Model => ModelName;

    public Task<IReadOnlyList<EmbeddingVector>> EmbedDocumentsAsync(
        IReadOnlyList<string> texts,
        CancellationToken ct)
    {
        IReadOnlyList<EmbeddingVector> result = texts.Select(Embed).ToArray();
        return Task.FromResult(result);
    }

    public Task<EmbeddingVector> EmbedQueryAsync(string text, CancellationToken ct) =>
        Task.FromResult(Embed(text));

    public static EmbeddingVector Embed(string text)
    {
        var values = new float[EmbeddingOptions.Dimensions];
        var normalized = NameMatcher.Normalize(text);
        var tokens = normalized.Split(' ', StringSplitOptions.RemoveEmptyEntries);

        if (tokens.Length == 0)
        {
            values[0] = 1f;
            return new EmbeddingVector(values);
        }

        foreach (var token in tokens)
        {
            var hash = SHA256.HashData(Encoding.UTF8.GetBytes(token));
            for (var i = 0; i < 4; i++)
            {
                var raw = BitConverter.ToUInt16(hash, i * 2);
                var index = raw % EmbeddingOptions.Dimensions;
                var sign = (hash[8 + i] & 1) == 0 ? 1f : -1f;
                values[index] += sign;
            }
        }

        double normSq = 0;
        for (var i = 0; i < values.Length; i++)
        {
            normSq += values[i] * values[i];
        }

        if (normSq <= 0)
        {
            values[0] = 1f;
            return new EmbeddingVector(values);
        }

        var invNorm = (float)(1.0 / Math.Sqrt(normSq));
        for (var i = 0; i < values.Length; i++)
        {
            values[i] *= invNorm;
        }

        return new EmbeddingVector(values);
    }
}

public static class VectorText
{
    public static string Format(EmbeddingVector vector) =>
        "[" + string.Join(",", vector.Values.Select(v => v.ToString("R", CultureInfo.InvariantCulture))) + "]";
}
