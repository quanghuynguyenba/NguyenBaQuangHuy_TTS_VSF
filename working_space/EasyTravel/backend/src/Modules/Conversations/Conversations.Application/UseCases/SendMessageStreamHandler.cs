using System.Runtime.CompilerServices;
using System.Text;
using Conversations.Application.Ports;
using Conversations.Domain;
using Shared.Kernel;
using Users.Contracts;

namespace Conversations.Application.UseCases;

public abstract record SendMessageStreamEvent
{
    public sealed record Context(
        string Intent,
        TripContext TripContext,
        IReadOnlyList<string> MissingSlots) : SendMessageStreamEvent;

    public sealed record Delta(string Text) : SendMessageStreamEvent;

    public sealed record Done(Guid MessageId, string FinishReason) : SendMessageStreamEvent;

    public sealed record Error(string Code, string Message, bool Retryable) : SendMessageStreamEvent;
}

public sealed class SendMessageStreamHandler(
    IConversationRepository repository,
    IAgentChatGateway gateway,
    IGuestContext guestContext,
    TimeProvider timeProvider,
    ConversationOptions options)
{
    public int LastMessageCount { get; private set; }

    public string LastContextIntent { get; private set; } = "-";

    public string LastContextStatus { get; private set; } = "-";

    public int LastMissingCount { get; private set; }

    public async Task<Result<IAsyncEnumerable<SendMessageStreamEvent>>> HandleAsync(
        Guid conversationId,
        string content,
        string? requestId,
        CancellationToken ct)
    {
        if (guestContext.GuestId is not { } guestId)
        {
            return Result<IAsyncEnumerable<SendMessageStreamEvent>>.Failure(
                new Error("GUEST_SESSION_REQUIRED", "Yêu cầu phiên khách hợp lệ."));
        }

        var conversation = await repository.FindByIdWithMessagesAsync(conversationId, ct);
        if (conversation is null || !conversation.IsOwnedBy(guestId))
        {
            return Result<IAsyncEnumerable<SendMessageStreamEvent>>.Failure(ConversationErrors.NotFound);
        }

        var normalized = content?.Trim() ?? string.Empty;
        var lastMessage = conversation.Messages.OrderBy(m => m.SequenceNumber).LastOrDefault();
        var isIdempotentRetry = lastMessage is not null
            && lastMessage.Role == MessageRole.User
            && string.Equals(lastMessage.Content, normalized, StringComparison.Ordinal);

        if (!isIdempotentRetry)
        {
            var now = timeProvider.GetUtcNow();
            var appendResult = conversation.AppendUserMessage(content ?? string.Empty, now);
            if (appendResult.IsFailure)
            {
                return Result<IAsyncEnumerable<SendMessageStreamEvent>>.Failure(appendResult.Error);
            }

            await repository.SaveChangesAsync(ct);
        }

        var recentMessages = conversation
            .GetRecentMessages(options.HistoryWindowSize)
            .Select(m => new GatewayMessage(m.Role, m.Content))
            .ToArray();

        LastMessageCount = recentMessages.Length;

        return Result<IAsyncEnumerable<SendMessageStreamEvent>>.Success(
            StreamInternalAsync(conversation, recentMessages, requestId, ct));
    }

    private async IAsyncEnumerable<SendMessageStreamEvent> StreamInternalAsync(
        Conversation conversation,
        IReadOnlyList<GatewayMessage> recentMessages,
        string? requestId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var buffer = new StringBuilder();
        var terminated = false;
        TripContext? pendingContext = null;

        await foreach (var chunk in gateway.StreamReplyAsync(
            conversation.Id,
            recentMessages,
            conversation.TripContext,
            requestId,
            ct))
        {
            switch (chunk)
            {
                case ChatStreamChunk.Context ctx:
                    pendingContext = ctx.TripContext;
                    LastContextIntent = ctx.Intent;
                    LastContextStatus = ctx.TripContext.Status == TripContextStatus.Ready ? "ready" : "collecting";
                    LastMissingCount = ctx.MissingSlots.Count;
                    yield return new SendMessageStreamEvent.Context(ctx.Intent, ctx.TripContext, ctx.MissingSlots);
                    break;

                case ChatStreamChunk.Delta delta:
                    if (buffer.Length + delta.Text.Length > Conversation.MaxMessageLength)
                    {
                        terminated = true;
                        yield return new SendMessageStreamEvent.Error(
                            "INTERNAL",
                            "Phản hồi quá dài nên chưa được lưu. Bạn thử hỏi ngắn gọn hơn nhé.",
                            false);
                        yield break;
                    }

                    buffer.Append(delta.Text);
                    yield return new SendMessageStreamEvent.Delta(delta.Text);
                    break;

                case ChatStreamChunk.Done done:
                    terminated = true;
                    var fullText = buffer.ToString();
                    if (!string.IsNullOrWhiteSpace(fullText))
                    {
                        var now = timeProvider.GetUtcNow();
                        var assistantResult = conversation.AppendAssistantMessage(fullText, now);
                        if (assistantResult.IsSuccess)
                        {
                            if (pendingContext is not null)
                            {
                                conversation.UpdateTripContext(pendingContext, now);
                            }

                            await repository.SaveChangesAsync(ct);
                            yield return new SendMessageStreamEvent.Done(assistantResult.Value.Id, done.FinishReason);
                            yield break;
                        }
                    }

                    yield return new SendMessageStreamEvent.Error(
                        "INTERNAL",
                        "Trợ lý chưa tạo được phản hồi phù hợp. Bạn thử gửi lại nhé.",
                        true);
                    yield break;

                case ChatStreamChunk.Error error:
                    terminated = true;
                    yield return new SendMessageStreamEvent.Error(error.Code, error.Message, error.Retryable);
                    yield break;
            }
        }

        if (!terminated)
        {
            yield return new SendMessageStreamEvent.Error(
                "INTERNAL",
                "Luồng phản hồi bị gián đoạn giữa chừng. Bạn thử gửi lại nhé.",
                true);
        }
    }
}
