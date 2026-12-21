namespace Conversations.Api;

internal sealed record TripContextResponse(
    string? Destination,
    int? DurationDays,
    long? BudgetVnd,
    string? PartyType,
    int? PartySize,
    int ClarificationRounds,
    string Status,
    IReadOnlyList<string> AssumedSlots);

internal sealed record CreateConversationResponse(Guid ConversationId, string? Title, DateTimeOffset CreatedAt);

internal sealed record MessageItemResponse(
    Guid MessageId,
    string Role,
    string Content,
    int SequenceNumber,
    DateTimeOffset CreatedAt);

internal sealed record GetConversationResponse(
    Guid ConversationId,
    string? Title,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt,
    IReadOnlyList<MessageItemResponse> Messages,
    TripContextResponse? TripContext);

internal sealed record SendMessageRequest(string Content);
