using Conversations.Application.Ports;
using Conversations.Domain;
using Shared.Kernel;
using Users.Contracts;

namespace Conversations.Application.UseCases;

public sealed class GetConversationHandler(
    IConversationRepository repository,
    IGuestContext guestContext)
{
    public async Task<Result<Conversation>> HandleAsync(Guid conversationId, CancellationToken ct)
    {
        if (guestContext.GuestId is not { } guestId)
        {
            return Result<Conversation>.Failure(new Error("GUEST_SESSION_REQUIRED", "Yêu cầu phiên khách hợp lệ."));
        }

        var conversation = await repository.FindByIdWithMessagesAsync(conversationId, ct);
        if (conversation is null || !conversation.IsOwnedBy(guestId))
        {
            return Result<Conversation>.Failure(ConversationErrors.NotFound);
        }

        return Result<Conversation>.Success(conversation);
    }
}
