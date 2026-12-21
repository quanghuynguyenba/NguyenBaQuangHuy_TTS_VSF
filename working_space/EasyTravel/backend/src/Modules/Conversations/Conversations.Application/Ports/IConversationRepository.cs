using Conversations.Domain;

namespace Conversations.Application.Ports;

public interface IConversationRepository
{
    Task<Conversation?> FindByIdWithMessagesAsync(Guid conversationId, CancellationToken ct);

    void Add(Conversation conversation);

    Task SaveChangesAsync(CancellationToken ct);
}
