using System.Runtime.CompilerServices;
using Conversations.Application.Ports;
using Conversations.Domain;
using Shared.AgentClient;

namespace Conversations.Infrastructure.Agent;

internal sealed class AgentChatGatewayAdapter(IAgentClient agentClient) : IAgentChatGateway
{
    public async IAsyncEnumerable<ChatStreamChunk> StreamReplyAsync(
        Guid conversationId,
        IReadOnlyList<GatewayMessage> messages,
        TripContext? tripContext,
        string? requestId,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var request = new AgentChatRequest(
            conversationId,
            "vi-VN",
            messages.Select(m => new AgentMessage(
                m.Role == MessageRole.Assistant ? AgentMessageRole.Assistant : AgentMessageRole.User,
                m.Content)).ToArray(),
            tripContext is null ? null : ToAgent(tripContext));

        await foreach (var evt in agentClient.StreamChatAsync(request, requestId, ct))
        {
            switch (evt)
            {
                case AgentStreamEvent.Context ctx:
                    var mapped = FromAgent(ctx.TripContext);
                    if (mapped is not null)
                    {
                        yield return new ChatStreamChunk.Context(ctx.Intent, mapped, ctx.MissingSlots);
                    }

                    break;

                case AgentStreamEvent.Delta delta:
                    yield return new ChatStreamChunk.Delta(delta.Text);
                    break;

                case AgentStreamEvent.Done done:
                    yield return new ChatStreamChunk.Done(done.FinishReason);
                    break;

                case AgentStreamEvent.Error error:
                    yield return new ChatStreamChunk.Error(
                        error.Code,
                        MapFriendlyMessage(error.Code),
                        error.Retryable);
                    break;

                default:
                    yield return new ChatStreamChunk.Error("INTERNAL", MapFriendlyMessage("INTERNAL"), false);
                    break;
            }
        }
    }

    internal static AgentTripContext ToAgent(TripContext context) =>
        new(
            context.Destination,
            context.DurationDays,
            context.BudgetVnd,
            context.PartyType switch
            {
                PartyType.Solo => "solo",
                PartyType.Group => "group",
                _ => null,
            },
            context.PartySize,
            context.ClarificationRounds,
            context.Status == TripContextStatus.Ready ? "ready" : "collecting",
            context.AssumedSlots);

    internal static TripContext? FromAgent(AgentTripContext context)
    {
        PartyType? partyType = context.PartyType switch
        {
            "solo" => PartyType.Solo,
            "group" => PartyType.Group,
            null => null,
            _ => (PartyType?)99,
        };

        if (partyType == (PartyType)99)
        {
            return null;
        }

        TripContextStatus? status = context.Status switch
        {
            "collecting" => TripContextStatus.Collecting,
            "ready" => TripContextStatus.Ready,
            _ => null,
        };

        if (status is null)
        {
            return null;
        }

        var result = TripContext.Create(
            context.Destination,
            context.DurationDays,
            context.BudgetVnd,
            partyType,
            context.PartySize,
            context.ClarificationRounds,
            status.Value,
            context.AssumedSlots);

        return result.IsSuccess ? result.Value : null;
    }

    private static string MapFriendlyMessage(string code) => code switch
    {
        "LLM_TIMEOUT" => "Trợ lý phản hồi quá lâu. Bạn thử gửi lại nhé.",
        "LLM_UNAVAILABLE" => "Trợ lý đang tạm gián đoạn. Bạn thử lại sau ít phút nhé.",
        "INVALID_REQUEST" => "Nội dung tin nhắn chưa hợp lệ. Bạn kiểm tra và gửi lại nhé.",
        _ => "Có lỗi xảy ra khi xử lý câu trả lời. Bạn thử gửi lại nhé.",
    };
}
