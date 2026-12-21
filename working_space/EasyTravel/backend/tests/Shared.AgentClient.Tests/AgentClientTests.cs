using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shared.AgentClient;
using Xunit;

namespace Shared.AgentClient.Tests;

public sealed class AgentClientTests
{
    private const string InternalToken = "test-internal-token";
    private static readonly JsonSerializerOptions FixtureJsonOptions = new() { PropertyNameCaseInsensitive = true };

    [Fact]
    public async Task Streams_deltas_then_done_and_sends_required_headers()
    {
        var sse = LoadFixture("chat-stream-ok.sse");
        HttpRequestMessage? capturedRequest = null;

        var handler = new StubHandler(req =>
        {
            capturedRequest = req;
            return Task.FromResult(CreateSseResponse(sse));
        });

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest(), requestId: "req-123"));

        Assert.NotNull(capturedRequest);
        Assert.Equal(InternalToken, capturedRequest.Headers.GetValues("X-Internal-Token").Single());
        Assert.Equal("req-123", capturedRequest.Headers.GetValues("X-Request-Id").Single());

        Assert.True(events.Count > 2);
        Assert.All(events.Take(events.Count - 1), e => Assert.IsType<AgentStreamEvent.Delta>(e));
        var done = Assert.IsType<AgentStreamEvent.Done>(events.Last());
        Assert.Equal("stop", done.FinishReason);
        Assert.Equal("Xin chào! Đây là phản hồi mẫu từ Easy Travel.", string.Concat(events.OfType<AgentStreamEvent.Delta>().Select(d => d.Text)));
    }

    [Fact]
    public async Task Parses_error_fixture_transcript()
    {
        var sse = LoadFixture("chat-stream-error.sse");
        var handler = new StubHandler(_ => Task.FromResult(CreateSseResponse(sse)));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, events.Count);
        Assert.Equal(new AgentStreamEvent.Delta("Đang "), events[0]);
        var error = Assert.IsType<AgentStreamEvent.Error>(events[1]);
        Assert.Equal("LLM_TIMEOUT", error.Code);
        Assert.True(error.Retryable);
    }

    [Fact]
    public async Task Retries_once_on_503_then_succeeds()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
            }

            return Task.FromResult(CreateSseResponse("event: done\ndata: {\"finishReason\":\"stop\"}\n\n"));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, attempts);
        Assert.Single(events);
        Assert.IsType<AgentStreamEvent.Done>(events[0]);
    }

    [Fact]
    public async Task Returns_LLM_UNAVAILABLE_after_two_503s_without_throwing()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("LLM_UNAVAILABLE", error.Code);
    }

    [Fact]
    public async Task Returns_LLM_TIMEOUT_when_first_event_times_out_without_retry()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            var content = new StreamContent(new DelayedStream(TimeSpan.FromSeconds(5), []));
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

        var client = CreateClient(handler, firstEventTimeoutSeconds: 1, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("LLM_TIMEOUT", error.Code);
    }

    [Fact]
    public async Task Returns_LLM_TIMEOUT_when_idle_between_events_without_retry()
    {
        var attempts = 0;
        var firstChunk = Encoding.UTF8.GetBytes("event: delta\ndata: {\"text\":\"Hi\"}\n\n");
        var handler = new StubHandler(_ =>
        {
            attempts++;
            var content = new StreamContent(new DelayedStream(TimeSpan.FromSeconds(5), firstChunk));
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

        var client = CreateClient(handler, firstEventTimeoutSeconds: 2, idleTimeoutSeconds: 1, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        Assert.Equal(2, events.Count);
        Assert.Equal(new AgentStreamEvent.Delta("Hi"), events[0]);
        var error = Assert.IsType<AgentStreamEvent.Error>(events[1]);
        Assert.Equal("LLM_TIMEOUT", error.Code);
    }

    [Fact]
    public async Task Returns_INTERNAL_error_on_401_without_retry()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Unauthorized));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
        Assert.False(error.Retryable);
    }

    [Fact]
    public async Task Returns_INTERNAL_error_on_malformed_sse_json()
    {
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: delta\ndata: {not-json}\n\n")));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Parses_context_event_before_delta()
    {
        var sse = LoadFixture("chat-stream-context.sse");
        var handler = new StubHandler(_ => Task.FromResult(CreateSseResponse(sse)));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var ctx = Assert.IsType<AgentStreamEvent.Context>(events[0]);
        Assert.Equal("plan_trip", ctx.Intent);
        Assert.Equal("Hà Nội", ctx.TripContext.Destination);
        Assert.Equal(2, ctx.TripContext.DurationDays);
        Assert.Equal(3_000_000, ctx.TripContext.BudgetVnd);
        Assert.Equal("ready", ctx.TripContext.Status);
        Assert.Empty(ctx.MissingSlots);
        Assert.IsType<AgentStreamEvent.Delta>(events[1]);
        Assert.IsType<AgentStreamEvent.Done>(events.Last());
    }

    [Fact]
    public async Task Serializes_trip_context_when_present_and_omits_when_null()
    {
        string? bodyWithNull = null;
        string? bodyWithContext = null;

        var handler = new StubHandler(async req =>
        {
            var raw = await req.Content!.ReadAsStringAsync();
            if (bodyWithNull is null)
            {
                bodyWithNull = raw;
            }
            else
            {
                bodyWithContext = raw;
            }

            return CreateSseResponse("event: done\ndata: {\"finishReason\":\"stop\"}\n\n");
        });

        var client = CreateClient(handler);
        var baseReq = LoadFixtureRequest();
        _ = await CollectAsync(client.StreamChatAsync(baseReq));
        var ctx = new AgentTripContext("Hà Nội", 2, 3_000_000, "solo", 1, 1, "ready", []);
        _ = await CollectAsync(client.StreamChatAsync(baseReq with { TripContext = ctx }));

        Assert.DoesNotContain("tripContext", bodyWithNull, StringComparison.Ordinal);
        Assert.Contains("\"tripContext\"", bodyWithContext, StringComparison.Ordinal);
        Assert.Contains("\"budgetVnd\":3000000", bodyWithContext, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Malformed_context_event_returns_INTERNAL_error()
    {
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: context\ndata: {\"intent\":\"plan_trip\"}\n\n")));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Serializes_request_with_camel_case_and_string_roles()
    {
        string? body = null;
        var handler = new StubHandler(async req =>
        {
            body = await req.Content!.ReadAsStringAsync();
            return CreateSseResponse("event: done\ndata: {\"finishReason\":\"stop\"}\n\n");
        });

        var client = CreateClient(handler);
        var request = new AgentChatRequest(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "vi-VN",
            [
                new AgentMessage(AgentMessageRole.User, "Xin chào"),
                new AgentMessage(AgentMessageRole.Assistant, "Chào bạn"),
                new AgentMessage(AgentMessageRole.User, "Gợi ý Hà Nội"),
            ]);

        await CollectAsync(client.StreamChatAsync(request));

        Assert.NotNull(body);
        Assert.Contains("\"conversationId\":\"00000000-0000-0000-0000-000000000001\"", body, StringComparison.Ordinal);
        Assert.Contains("\"locale\":\"vi-VN\"", body, StringComparison.Ordinal);
        Assert.Contains("\"role\":\"user\"", body, StringComparison.Ordinal);
        Assert.Contains("\"role\":\"assistant\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("\"User\"", body, StringComparison.Ordinal);
        Assert.DoesNotContain("\"Assistant\"", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Retries_once_on_502_then_succeeds()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            if (attempts == 1)
            {
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadGateway));
            }

            return Task.FromResult(CreateSseResponse("event: done\ndata: {\"finishReason\":\"stop\"}\n\n"));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, attempts);
        Assert.IsType<AgentStreamEvent.Done>(Assert.Single(events));
    }

    [Fact]
    public async Task Returns_LLM_UNAVAILABLE_when_connection_fails_after_retries()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            throw new HttpRequestException("connection refused");
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("LLM_UNAVAILABLE", error.Code);
        Assert.True(error.Retryable);
    }

    [Fact]
    public async Task Returns_LLM_UNAVAILABLE_when_connect_times_out_after_retries()
    {
        var attempts = 0;
        var handler = new StubHandler(async (_, cancellationToken) =>
        {
            attempts++;
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

        var client = CreateClient(handler, maxRetries: 1, connectTimeoutSeconds: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(2, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("LLM_UNAVAILABLE", error.Code);
    }

    [Fact]
    public async Task Returns_INVALID_REQUEST_on_422_without_retry()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.UnprocessableEntity));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INVALID_REQUEST", error.Code);
        Assert.False(error.Retryable);
    }

    [Fact]
    public async Task Does_not_retry_500_and_returns_INTERNAL()
    {
        var attempts = 0;
        var handler = new StubHandler(_ =>
        {
            attempts++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Returns_INTERNAL_when_stream_drops_after_first_event_without_retry()
    {
        var attempts = 0;
        var firstChunk = Encoding.UTF8.GetBytes("event: delta\ndata: {\"text\":\"Hi\"}\n\n");
        var handler = new StubHandler(_ =>
        {
            attempts++;
            var content = new StreamContent(new ChunkThenThrowStream(firstChunk));
            content.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue("text/event-stream");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        });

        var client = CreateClient(handler, maxRetries: 1);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        Assert.Equal(1, attempts);
        Assert.Equal(2, events.Count);
        Assert.Equal(new AgentStreamEvent.Delta("Hi"), events[0]);
        var error = Assert.IsType<AgentStreamEvent.Error>(events[1]);
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Returns_INTERNAL_when_delta_payload_omits_text()
    {
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: delta\ndata: {}\n\n")));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
        Assert.False(error.Retryable);
    }

    [Fact]
    public async Task Returns_INTERNAL_when_delta_text_is_not_a_string()
    {
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: delta\ndata: {\"text\":1}\n\n")));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Returns_INTERNAL_when_error_payload_omits_message()
    {
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: error\ndata: {\"code\":\"LLM_TIMEOUT\"}\n\n")));

        var client = CreateClient(handler);
        var events = await CollectAsync(client.StreamChatAsync(LoadFixtureRequest()));

        var error = Assert.IsType<AgentStreamEvent.Error>(Assert.Single(events));
        Assert.Equal("INTERNAL", error.Code);
    }

    [Fact]
    public async Task Logs_do_not_include_chat_content_or_internal_token()
    {
        var logger = new CapturingLogger();
        const string secretContent = "SUPER_PRIVATE_TRIP_DETAIL_12345";
        var handler = new StubHandler(_ =>
            Task.FromResult(CreateSseResponse("event: done\ndata: {\"finishReason\":\"stop\"}\n\n")));

        var client = CreateClient(handler, logger: logger);
        var request = new AgentChatRequest(
            Guid.Parse("00000000-0000-0000-0000-000000000001"),
            "vi-VN",
            [new AgentMessage(AgentMessageRole.User, secretContent)]);

        await CollectAsync(client.StreamChatAsync(request, requestId: "req-log-1"));

        var joined = string.Join('\n', logger.Messages);
        Assert.DoesNotContain(secretContent, joined, StringComparison.Ordinal);
        Assert.DoesNotContain(InternalToken, joined, StringComparison.Ordinal);
        Assert.Contains("00000000-0000-0000-0000-000000000001", joined, StringComparison.Ordinal);
        Assert.Contains("req-log-1", joined, StringComparison.Ordinal);
    }

    private static AgentClient CreateClient(
        HttpMessageHandler handler,
        int firstEventTimeoutSeconds = 5,
        int idleTimeoutSeconds = 5,
        int maxRetries = 1,
        int connectTimeoutSeconds = 3,
        ILogger<AgentClient>? logger = null)
    {
        var factory = new StubHttpClientFactory(new HttpClient(handler)
        {
            BaseAddress = new Uri("http://127.0.0.1:8001"),
            Timeout = Timeout.InfiniteTimeSpan,
        });

        var options = Options.Create(new AgentClientOptions
        {
            BaseUrl = new Uri("http://127.0.0.1:8001"),
            InternalToken = InternalToken,
            ConnectTimeoutSeconds = connectTimeoutSeconds,
            FirstEventTimeoutSeconds = firstEventTimeoutSeconds,
            IdleTimeoutSeconds = idleTimeoutSeconds,
            MaxRetries = maxRetries,
        });

        return new AgentClient(factory, options, logger ?? NullLogger<AgentClient>.Instance);
    }

    private static HttpResponseMessage CreateSseResponse(string sseContent) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(sseContent, Encoding.UTF8, "text/event-stream"),
        };

    private static async Task<List<AgentStreamEvent>> CollectAsync(IAsyncEnumerable<AgentStreamEvent> source)
    {
        var list = new List<AgentStreamEvent>();
        await foreach (var item in source)
        {
            list.Add(item);
        }

        return list;
    }

    private static string LoadFixture(string fileName)
    {
        var root = FindRepoRoot();
        return File.ReadAllText(Path.Combine(root, "contracts", "agent", "v1", fileName), Encoding.UTF8);
    }

    private static AgentChatRequest LoadFixtureRequest()
    {
        var json = LoadFixture("chat-request.json");
        return JsonSerializer.Deserialize<AgentChatRequest>(json, FixtureJsonOptions)!;
    }

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (Directory.Exists(Path.Combine(directory.FullName, "contracts", "agent", "v1")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate EasyTravel root containing contracts/agent/v1.");
    }

    private sealed class StubHttpClientFactory(HttpClient client) : IHttpClientFactory
    {
        public HttpClient CreateClient(string name) => client;
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _responder;

        public StubHandler(Func<HttpRequestMessage, Task<HttpResponseMessage>> responder)
            => _responder = (request, _) => responder(request);

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
            => _responder = responder;

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => _responder(request, cancellationToken);
    }

    private sealed class DelayedStream(TimeSpan delayAfterFirst, byte[] firstChunk) : Stream
    {
        private bool _sentFirst;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_sentFirst && firstChunk.Length > 0)
            {
                _sentFirst = true;
                firstChunk.CopyTo(buffer);
                return firstChunk.Length;
            }

            await Task.Delay(delayAfterFirst, cancellationToken);
            return 0;
        }
    }

    private sealed class ChunkThenThrowStream(byte[] firstChunk) : Stream
    {
        private bool _sentFirst;

        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override void Flush() => throw new NotSupportedException();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            if (!_sentFirst)
            {
                _sentFirst = true;
                firstChunk.CopyTo(buffer);
                return ValueTask.FromResult(firstChunk.Length);
            }

            throw new IOException("connection reset");
        }
    }

    private sealed class CapturingLogger : ILogger<AgentClient>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Messages.Add(formatter(state, exception));
        }
    }
}
