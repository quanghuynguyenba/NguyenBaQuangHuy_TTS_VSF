using System.Text.RegularExpressions;
using Shared.Kernel;

namespace Conversations.Domain;

public sealed partial class Conversation
{
    public const int MaxMessageLength = 4000;
    public const int MaxTitleLength = 80;

    private readonly List<Message> _messages = [];

    private Conversation()
    {
    }

    private Conversation(Guid id, Guid guestId, DateTimeOffset now)
    {
        Id = id;
        GuestId = guestId;
        CreatedAt = now;
        UpdatedAt = now;
    }

    public Guid Id { get; private set; }

    public Guid GuestId { get; private set; }

    public string? Title { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public TripContext? TripContext { get; private set; }

    public IReadOnlyList<Message> Messages => _messages;

    public static Conversation Create(Guid guestId, DateTimeOffset now) =>
        new(Guid.CreateVersion7(now), guestId, now);

    public bool IsOwnedBy(Guid guestId) => GuestId == guestId;

    public void UpdateTripContext(TripContext context, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(context);
        TripContext = context;
        UpdatedAt = now;
    }

    public Result<Message> AppendUserMessage(string content, DateTimeOffset now)
    {
        var normalized = content?.Trim() ?? string.Empty;
        if (normalized.Length == 0 || normalized.Length > MaxMessageLength)
        {
            return Result<Message>.Failure(ConversationErrors.InvalidMessage);
        }

        var message = AppendMessage(MessageRole.User, normalized, now);

        if (Title is null)
        {
            var collapsed = WhitespaceRegex().Replace(normalized, " ");
            Title = collapsed.Length <= MaxTitleLength
                ? collapsed
                : collapsed[..MaxTitleLength];
        }

        return Result<Message>.Success(message);
    }

    public Result<Message> AppendAssistantMessage(string content, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(content) || content.Length > MaxMessageLength)
        {
            return Result<Message>.Failure(ConversationErrors.InvalidMessage);
        }

        var message = AppendMessage(MessageRole.Assistant, content, now);
        return Result<Message>.Success(message);
    }

    public IReadOnlyList<Message> GetRecentMessages(int maxCount)
    {
        if (maxCount <= 0 || _messages.Count == 0)
        {
            return [];
        }

        return _messages
            .OrderBy(m => m.SequenceNumber)
            .TakeLast(maxCount)
            .ToArray();
    }

    private Message AppendMessage(MessageRole role, string content, DateTimeOffset now)
    {
        var nextSequence = _messages.Count == 0
            ? 1
            : _messages.Max(m => m.SequenceNumber) + 1;

        var message = new Message(
            Guid.CreateVersion7(now),
            Id,
            role,
            content,
            nextSequence,
            now);

        _messages.Add(message);
        UpdatedAt = now;
        return message;
    }

    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
