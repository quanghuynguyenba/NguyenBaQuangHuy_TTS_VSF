namespace Conversations.Domain;

public sealed class Message
{
    private Message()
    {
        Content = string.Empty;
    }

    internal Message(
        Guid id,
        Guid conversationId,
        MessageRole role,
        string content,
        int sequenceNumber,
        DateTimeOffset createdAt)
    {
        Id = id;
        ConversationId = conversationId;
        Role = role;
        Content = content;
        SequenceNumber = sequenceNumber;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }

    public Guid ConversationId { get; private set; }

    public MessageRole Role { get; private set; }

    public string Content { get; private set; }

    public int SequenceNumber { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }
}
