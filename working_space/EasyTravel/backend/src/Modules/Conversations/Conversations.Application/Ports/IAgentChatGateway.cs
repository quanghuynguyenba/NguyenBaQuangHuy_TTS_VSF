using Conversations.Domain;

namespace Conversations.Application.Ports;

public sealed record GatewayMessage(MessageRole Role, string Content);

public abstract record ChatStreamChunk
{
    public sealed record Context(
        string Intent,
        TripContext TripContext,
        IReadOnlyList<string> MissingSlots) : ChatStreamChunk;

    public sealed record Delta(string Text) : ChatStreamChunk;

    public sealed record Done(string FinishReason) : ChatStreamChunk;

    public sealed record Error(string Code, string Message, bool Retryable) : ChatStreamChunk;
}

public interface IAgentChatGateway
{
    IAsyncEnumerable<ChatStreamChunk> StreamReplyAsync(
        Guid conversationId,
        IReadOnlyList<GatewayMessage> messages,
        TripContext? tripContext,
        string? requestId,
        CancellationToken ct);
}
