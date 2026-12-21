using Conversations.Application.Ports;
using Conversations.Application.UseCases;
using Conversations.Domain;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Conversations.Application.Tests;

public sealed class SendMessageStreamTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Saves_user_and_assistant_messages_on_done()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Delta("Xin "),
                new ChatStreamChunk.Delta("chào Hà Nội."),
                new ChatStreamChunk.Done("stop"),
            ],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions { HistoryWindowSize = 20 });

        var start = await handler.HandleAsync(conversation.Id, "Gợi ý đi chơi", "req-1", CancellationToken.None);
        Assert.True(start.IsSuccess);

        var events = await CollectAsync(start.Value);

        Assert.Equal(3, events.Count);
        Assert.IsType<SendMessageStreamEvent.Done>(events.Last());
        Assert.Equal(2, conversation.Messages.Count);
        Assert.Equal(MessageRole.User, conversation.Messages[0].Role);
        Assert.Equal(MessageRole.Assistant, conversation.Messages[1].Role);
        Assert.Equal("Xin chào Hà Nội.", conversation.Messages[1].Content);
    }

    [Fact]
    public async Task Sends_at_most_history_window_messages_in_order()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        conversation.AppendUserMessage("u1", Start);
        conversation.AppendAssistantMessage("a1", Start.AddSeconds(1));
        conversation.AppendUserMessage("u2", Start.AddSeconds(2));
        repo.Add(conversation);

        var gateway = new FakeAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Delta("ok"), new ChatStreamChunk.Done("stop")],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start.AddSeconds(3)),
            new ConversationOptions { HistoryWindowSize = 2 });

        var start = await handler.HandleAsync(conversation.Id, "u3", null, CancellationToken.None);
        _ = await CollectAsync(start.Value);

        Assert.NotNull(gateway.LastMessages);
        Assert.Equal(2, gateway.LastMessages.Count);
        Assert.Equal(["u2", "u3"], gateway.LastMessages.Select(m => m.Content));
    }

    [Fact]
    public async Task Does_not_save_assistant_message_on_gateway_error()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Delta("Đang xử lý..."),
                new ChatStreamChunk.Error("LLM_TIMEOUT", "Quá thời gian", true),
            ],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var start = await handler.HandleAsync(conversation.Id, "Xin chào", null, CancellationToken.None);
        var events = await CollectAsync(start.Value);

        Assert.IsType<SendMessageStreamEvent.Error>(events.Last());
        Assert.Single(conversation.Messages);
        Assert.Equal(MessageRole.User, conversation.Messages[0].Role);
    }

    [Fact]
    public async Task Returns_not_found_for_other_guest()
    {
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(Guid.NewGuid(), Start);
        repo.Add(conversation);
        var handler = new SendMessageStreamHandler(
            repo,
            new FakeAgentChatGateway(),
            new FakeGuestContext(Guid.NewGuid()),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var result = await handler.HandleAsync(conversation.Id, "Xin chào", null, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ConversationErrors.NotFound, result.Error);
    }

    [Fact]
    public async Task Rejects_invalid_message_before_calling_gateway()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway();
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var result = await handler.HandleAsync(conversation.Id, "   ", null, CancellationToken.None);

        Assert.True(result.IsFailure);
        Assert.Equal(ConversationErrors.InvalidMessage, result.Error);
        Assert.Null(gateway.LastMessages);
    }

    [Fact]
    public async Task Stream_ending_without_done_does_not_save_assistant_message()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Delta("Đang viết ")],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var start = await handler.HandleAsync(conversation.Id, "Xin chào", null, CancellationToken.None);
        var events = await CollectAsync(start.Value);

        Assert.DoesNotContain(events, e => e is SendMessageStreamEvent.Done);
        Assert.IsType<SendMessageStreamEvent.Error>(events.Last());
        Assert.Single(conversation.Messages);
    }

    [Fact]
    public async Task Assistant_text_over_4000_chars_is_not_saved()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Delta(new string('a', 4001)), new ChatStreamChunk.Done("stop")],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var start = await handler.HandleAsync(conversation.Id, "Xin chào", null, CancellationToken.None);
        var events = await CollectAsync(start.Value);

        Assert.IsType<SendMessageStreamEvent.Error>(events.Last());
        Assert.Single(conversation.Messages);
        Assert.Equal(MessageRole.User, conversation.Messages[0].Role);
    }

    [Fact]
    public async Task Retry_after_gateway_error_does_not_duplicate_user_message()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);
        var gateway = new FakeAgentChatGateway
        {
            Chunks = [new ChatStreamChunk.Error("LLM_TIMEOUT", "Quá lâu", true)],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var first = await handler.HandleAsync(conversation.Id, "Xin chào", null, CancellationToken.None);
        _ = await CollectAsync(first.Value);

        gateway.Chunks = [new ChatStreamChunk.Delta("Chào bạn."), new ChatStreamChunk.Done("stop")];
        var retry = await handler.HandleAsync(conversation.Id, " Xin chào ", null, CancellationToken.None);
        var events = await CollectAsync(retry.Value);

        Assert.IsType<SendMessageStreamEvent.Done>(events.Last());
        Assert.Equal(2, conversation.Messages.Count);
        Assert.Equal([MessageRole.User, MessageRole.Assistant], conversation.Messages.Select(m => m.Role));
        Assert.Equal(["Xin chào"], gateway.LastMessages!.Select(m => m.Content));
    }

    [Fact]
    public async Task Sends_current_trip_context_and_persists_new_context_on_done()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        var prev = TripContext.Create(
            "Hà Nội", null, null, null, null, 1, TripContextStatus.Collecting, []).Value;
        conversation.UpdateTripContext(prev, Start);
        repo.Add(conversation);

        var next = TripContext.Create(
            "Hà Nội", 2, 3_000_000, PartyType.Solo, 1, 1, TripContextStatus.Ready, []).Value;
        var gateway = new FakeAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Context("plan_trip", next, []),
                new ChatStreamChunk.Delta("Lịch trình gợi ý."),
                new ChatStreamChunk.Done("stop"),
            ],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var start = await handler.HandleAsync(conversation.Id, "2 ngày 3 triệu một mình", null, CancellationToken.None);
        var events = await CollectAsync(start.Value);

        Assert.Equal(prev, gateway.LastTripContext);
        Assert.IsType<SendMessageStreamEvent.Context>(events[0]);
        Assert.Equal(next, conversation.TripContext);
        Assert.Equal("plan_trip", handler.LastContextIntent);
        Assert.Equal("ready", handler.LastContextStatus);
        Assert.Equal(0, handler.LastMissingCount);
    }

    [Fact]
    public async Task Does_not_persist_trip_context_on_error()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var conversation = Conversation.Create(guestId, Start);
        repo.Add(conversation);

        var next = TripContext.Create(
            "Hà Nội", 2, null, null, null, 1, TripContextStatus.Collecting, []).Value;
        var gateway = new FakeAgentChatGateway
        {
            Chunks =
            [
                new ChatStreamChunk.Context("plan_trip", next, ["budget", "party"]),
                new ChatStreamChunk.Error("LLM_TIMEOUT", "Quá thời gian", true),
            ],
        };
        var handler = new SendMessageStreamHandler(
            repo,
            gateway,
            new FakeGuestContext(guestId),
            new FakeTimeProvider(Start),
            new ConversationOptions());

        var start = await handler.HandleAsync(conversation.Id, "Hà Nội 2 ngày", null, CancellationToken.None);
        _ = await CollectAsync(start.Value);

        Assert.Null(conversation.TripContext);
    }

    private static async Task<List<SendMessageStreamEvent>> CollectAsync(IAsyncEnumerable<SendMessageStreamEvent> stream)
    {
        var list = new List<SendMessageStreamEvent>();
        await foreach (var evt in stream)
        {
            list.Add(evt);
        }

        return list;
    }
}
