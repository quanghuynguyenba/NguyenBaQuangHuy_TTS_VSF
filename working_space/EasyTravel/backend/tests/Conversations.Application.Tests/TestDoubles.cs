using Conversations.Application.Ports;
using Conversations.Domain;
using Users.Contracts;

namespace Conversations.Application.Tests;

internal sealed class FakeGuestContext(Guid? guestId) : IGuestContext
{
    public Guid? GuestId { get; set; } = guestId;
}

internal sealed class InMemoryConversationRepository : IConversationRepository
{
    public List<Conversation> Items { get; } = [];

    public int SaveCalls { get; private set; }

    public Task<Conversation?> FindByIdWithMessagesAsync(Guid conversationId, CancellationToken ct) =>
        Task.FromResult(Items.SingleOrDefault(c => c.Id == conversationId));

    public void Add(Conversation conversation) => Items.Add(conversation);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        SaveCalls++;
        return Task.CompletedTask;
    }
}

internal sealed class FakeAgentChatGateway : IAgentChatGateway
{
    public IReadOnlyList<GatewayMessage>? LastMessages { get; private set; }

    public TripContext? LastTripContext { get; private set; }

    public List<ChatStreamChunk> Chunks { get; set; } = [];

    public async IAsyncEnumerable<ChatStreamChunk> StreamReplyAsync(
        Guid conversationId,
        IReadOnlyList<GatewayMessage> messages,
        TripContext? tripContext,
        string? requestId,
        [System.Runtime.CompilerServices.EnumeratorCancellation] CancellationToken ct)
    {
        LastMessages = messages;
        LastTripContext = tripContext;
        await Task.Yield();
        foreach (var chunk in Chunks)
        {
            yield return chunk;
        }
    }
}
