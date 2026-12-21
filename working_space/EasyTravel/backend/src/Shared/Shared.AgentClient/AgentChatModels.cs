using System.Text.Json.Serialization;

namespace Shared.AgentClient;

[JsonConverter(typeof(JsonStringEnumConverter<AgentMessageRole>))]
public enum AgentMessageRole
{
    [JsonStringEnumMemberName("user")]
    User,

    [JsonStringEnumMemberName("assistant")]
    Assistant,
}

public sealed record AgentMessage(AgentMessageRole Role, string Content);

public sealed record AgentTripContext(
    string? Destination,
    int? DurationDays,
    long? BudgetVnd,
    string? PartyType,
    int? PartySize,
    int ClarificationRounds,
    string Status,
    IReadOnlyList<string> AssumedSlots);

public sealed record AgentChatRequest(
    Guid ConversationId,
    string Locale,
    IReadOnlyList<AgentMessage> Messages,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    AgentTripContext? TripContext = null);

public abstract record AgentStreamEvent
{
    public sealed record Context(
        string Intent,
        AgentTripContext TripContext,
        IReadOnlyList<string> MissingSlots) : AgentStreamEvent;

    public sealed record Delta(string Text) : AgentStreamEvent;

    public sealed record Done(string FinishReason) : AgentStreamEvent;

    public sealed record Error(string Code, string Message, bool Retryable) : AgentStreamEvent;
}
