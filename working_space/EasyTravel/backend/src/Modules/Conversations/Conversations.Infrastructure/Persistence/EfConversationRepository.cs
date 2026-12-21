using Conversations.Application.Ports;
using Conversations.Domain;
using Microsoft.EntityFrameworkCore;

namespace Conversations.Infrastructure.Persistence;

internal sealed class EfConversationRepository(ConversationsDbContext dbContext) : IConversationRepository
{
    public Task<Conversation?> FindByIdWithMessagesAsync(Guid conversationId, CancellationToken ct) =>
        dbContext.Conversations
            .Include(c => c.Messages.OrderBy(m => m.SequenceNumber))
            .SingleOrDefaultAsync(c => c.Id == conversationId, ct);

    public void Add(Conversation conversation) =>
        dbContext.Conversations.Add(conversation);

    public Task SaveChangesAsync(CancellationToken ct) =>
        dbContext.SaveChangesAsync(ct);
}
