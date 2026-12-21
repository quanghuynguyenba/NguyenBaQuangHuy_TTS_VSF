using System.Diagnostics;
using System.Net;
using System.Net.ServerSentEvents;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Shared.AgentClient;

public sealed partial class AgentClient(
    IHttpClientFactory httpClientFactory,
    IOptions<AgentClientOptions> options,
    ILogger<AgentClient> logger) : IAgentClient
{
    public const string HttpClientName = "agent-stream";

    private const string InternalTokenHeader = "X-Internal-Token";
    private const string RequestIdHeader = "X-Request-Id";
    private const string ChatStreamPath = "/v1/chat/stream";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public async IAsyncEnumerable<AgentStreamEvent> StreamChatAsync(
        AgentChatRequest request,
        string? requestId = null,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        var opts = options.Value;
        var resolvedRequestId = string.IsNullOrWhiteSpace(requestId)
            ? Guid.NewGuid().ToString("N")
            : requestId;
        var totalChars = request.Messages.Sum(m => m.Content.Length);
        var stopwatch = Stopwatch.StartNew();
        var serializedBody = JsonSerializer.Serialize(request, JsonOptions);

        HttpResponseMessage? response = null;
        AgentStreamEvent.Error? connectError = null;
        var maxAttempts = opts.MaxRetries + 1;
        var outcome = "unknown";

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            using var requestMessage = new HttpRequestMessage(HttpMethod.Post, ChatStreamPath)
            {
                Content = new StringContent(serializedBody, Encoding.UTF8, "application/json"),
            };
            requestMessage.Headers.Add(InternalTokenHeader, opts.InternalToken);
            requestMessage.Headers.Add(RequestIdHeader, resolvedRequestId);

            using var connectCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            connectCts.CancelAfter(TimeSpan.FromSeconds(opts.ConnectTimeoutSeconds));

            try
            {
                var client = httpClientFactory.CreateClient(HttpClientName);
                var candidate = await client.SendAsync(
                    requestMessage,
                    HttpCompletionOption.ResponseHeadersRead,
                    connectCts.Token);

                if (candidate.IsSuccessStatusCode)
                {
                    response = candidate;
                    break;
                }

                var statusCode = candidate.StatusCode;
                candidate.Dispose();

                if (IsRetryableStatus(statusCode) && attempt < maxAttempts)
                {
                    LogRetry(logger, request.ConversationId, resolvedRequestId, attempt, (int)statusCode);
                    continue;
                }

                outcome = IsRetryableStatus(statusCode) ? "LLM_UNAVAILABLE" : "INTERNAL";
                connectError = statusCode switch
                {
                    HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable =>
                        new AgentStreamEvent.Error("LLM_UNAVAILABLE", "Trợ lý AI tạm thời không khả dụng.", true),
                    HttpStatusCode.UnprocessableEntity =>
                        new AgentStreamEvent.Error("INVALID_REQUEST", "Yêu cầu tới trợ lý AI không hợp lệ.", false),
                    _ =>
                        new AgentStreamEvent.Error("INTERNAL", "Không thể kết nối tới trợ lý AI.", false),
                };
                break;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                outcome = "cancelled";
                LogStreamFinished(logger, request.ConversationId, resolvedRequestId, request.Messages.Count, totalChars, outcome, stopwatch.ElapsedMilliseconds);
                yield break;
            }
            catch (Exception ex) when (ex is HttpRequestException or OperationCanceledException)
            {
                if (attempt < maxAttempts)
                {
                    LogRetryException(logger, request.ConversationId, resolvedRequestId, attempt, ex.GetType().Name);
                    continue;
                }

                outcome = "LLM_UNAVAILABLE";
                connectError = new AgentStreamEvent.Error("LLM_UNAVAILABLE", "Trợ lý AI tạm thời không khả dụng.", true);
                break;
            }
        }

        if (connectError is not null)
        {
            LogStreamFinished(logger, request.ConversationId, resolvedRequestId, request.Messages.Count, totalChars, outcome, stopwatch.ElapsedMilliseconds);
            yield return connectError;
            yield break;
        }

        if (response is null)
        {
            outcome = "LLM_UNAVAILABLE";
            LogStreamFinished(logger, request.ConversationId, resolvedRequestId, request.Messages.Count, totalChars, outcome, stopwatch.ElapsedMilliseconds);
            yield return new AgentStreamEvent.Error("LLM_UNAVAILABLE", "Trợ lý AI tạm thời không khả dụng.", true);
            yield break;
        }

        using (response)
        {
            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var streamCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var parser = SseParser.Create(stream);
            await using var enumerator = parser.EnumerateAsync(streamCts.Token).GetAsyncEnumerator(streamCts.Token);

            var receivedAnyEvent = false;
            while (true)
            {
                var timeoutSeconds = receivedAnyEvent
                    ? opts.IdleTimeoutSeconds
                    : opts.FirstEventTimeoutSeconds;
                streamCts.CancelAfter(TimeSpan.FromSeconds(timeoutSeconds));

                bool hasNext;
                AgentStreamEvent? terminalError = null;
                try
                {
                    hasNext = await enumerator.MoveNextAsync();
                }
                catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
                {
                    outcome = "cancelled";
                    break;
                }
                catch (OperationCanceledException)
                {
                    outcome = "LLM_TIMEOUT";
                    terminalError = new AgentStreamEvent.Error(
                        "LLM_TIMEOUT",
                        "Yêu cầu tới trợ lý AI quá thời gian.",
                        true);
                    hasNext = false;
                }
                catch (Exception)
                {
                    outcome = "INTERNAL";
                    terminalError = new AgentStreamEvent.Error(
                        "INTERNAL",
                        "Đã xảy ra lỗi khi đọc luồng phản hồi từ trợ lý AI.",
                        false);
                    hasNext = false;
                }

                if (terminalError is not null)
                {
                    yield return terminalError;
                    break;
                }

                if (!hasNext)
                {
                    break;
                }

                receivedAnyEvent = true;
                var sseItem = enumerator.Current;
                var parsed = ParseSseItem(sseItem);
                if (parsed is AgentStreamEvent.Done)
                {
                    outcome = "done";
                    yield return parsed;
                    break;
                }

                if (parsed is AgentStreamEvent.Error err)
                {
                    outcome = err.Code;
                    yield return err;
                    break;
                }

                yield return parsed;
            }
        }

        LogStreamFinished(logger, request.ConversationId, resolvedRequestId, request.Messages.Count, totalChars, outcome, stopwatch.ElapsedMilliseconds);
    }

    private static bool IsRetryableStatus(HttpStatusCode statusCode) =>
        statusCode is HttpStatusCode.BadGateway or HttpStatusCode.ServiceUnavailable;

    private static AgentStreamEvent ParseSseItem(SseItem<string> item)
    {
        try
        {
            return item.EventType switch
            {
                "context" => ParseContext(item.Data),
                "delta" => ParseDelta(item.Data),
                "done" => ParseDone(item.Data),
                "error" => ParseError(item.Data),
                _ => new AgentStreamEvent.Error("INTERNAL", "Nhận được sự kiện SSE không hợp lệ.", false),
            };
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }
    }

    private static AgentStreamEvent ParseContext(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("intent", out var intentProp)
            || intentProp.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("tripContext", out var ctxProp)
            || ctxProp.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("missingSlots", out var missingProp)
            || missingProp.ValueKind != JsonValueKind.Array)
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        var intent = intentProp.GetString();
        if (string.IsNullOrEmpty(intent))
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        var missingSlots = new List<string>();
        foreach (var item in missingProp.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.String || item.GetString() is not { } s)
            {
                return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
            }

            missingSlots.Add(s);
        }

        var tripContext = JsonSerializer.Deserialize<AgentTripContext>(ctxProp.GetRawText(), JsonOptions);
        if (tripContext is null || tripContext.AssumedSlots is null || string.IsNullOrEmpty(tripContext.Status))
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        return new AgentStreamEvent.Context(intent, tripContext, missingSlots);
    }

    private static AgentStreamEvent ParseDelta(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("text", out var textProp)
            || textProp.ValueKind != JsonValueKind.String)
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        return new AgentStreamEvent.Delta(textProp.GetString() ?? string.Empty);
    }

    private static AgentStreamEvent ParseDone(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object)
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        var finishReason = "stop";
        if (root.TryGetProperty("finishReason", out var prop))
        {
            if (prop.ValueKind != JsonValueKind.String)
            {
                return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
            }

            finishReason = prop.GetString() ?? "stop";
        }

        return new AgentStreamEvent.Done(finishReason);
    }

    private static AgentStreamEvent.Error ParseError(string data)
    {
        using var doc = JsonDocument.Parse(data);
        var root = doc.RootElement;
        if (root.ValueKind != JsonValueKind.Object
            || !root.TryGetProperty("code", out var codeProp)
            || codeProp.ValueKind != JsonValueKind.String
            || !root.TryGetProperty("message", out var messageProp)
            || messageProp.ValueKind != JsonValueKind.String)
        {
            return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
        }

        var retryable = false;
        if (root.TryGetProperty("retryable", out var retryProp))
        {
            if (retryProp.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            {
                return new AgentStreamEvent.Error("INTERNAL", "Dữ liệu SSE từ trợ lý AI bị lỗi định dạng.", false);
            }

            retryable = retryProp.GetBoolean();
        }

        return new AgentStreamEvent.Error(
            codeProp.GetString() ?? "INTERNAL",
            messageProp.GetString() ?? string.Empty,
            retryable);
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Agent chat stream retry scheduled conversation_id={ConversationId} request_id={RequestId} attempt={Attempt} status_code={StatusCode}")]
    private static partial void LogRetry(ILogger logger, Guid conversationId, string requestId, int attempt, int statusCode);

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Agent chat stream retry scheduled conversation_id={ConversationId} request_id={RequestId} attempt={Attempt} exception_type={ExceptionType}")]
    private static partial void LogRetryException(ILogger logger, Guid conversationId, string requestId, int attempt, string exceptionType);

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Agent chat stream finished conversation_id={ConversationId} request_id={RequestId} message_count={MessageCount} total_chars={TotalChars} outcome={Outcome} duration_ms={DurationMs}")]
    private static partial void LogStreamFinished(
        ILogger logger,
        Guid conversationId,
        string requestId,
        int messageCount,
        int totalChars,
        string outcome,
        long durationMs);
}
