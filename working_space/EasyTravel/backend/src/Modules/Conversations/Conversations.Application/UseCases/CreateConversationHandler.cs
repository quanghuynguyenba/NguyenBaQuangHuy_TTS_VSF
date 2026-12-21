using Conversations.Application.Ports;
using Conversations.Domain;
using Shared.Kernel;
using Users.Contracts;

namespace Conversations.Application.UseCases;

public sealed class CreateConversationHandler(
    IConversationRepository repository,
    IGuestContext guestContext,
    TimeProvider timeProvider)
{
    public async Task<Result<Conversation>> HandleAsync(CancellationToken ct)
    {
        if (guestContext.GuestId is not { } guestId)
        {
            return Result<Conversation>.Failure(new Error("GUEST_SESSION_REQUIRED", "Yêu cầu phiên khách hợp lệ."));
        }

        var conversation = Conversation.Create(guestId, timeProvider.GetUtcNow());
        repository.Add(conversation);
        await repository.SaveChangesAsync(ct);

        return Result<Conversation>.Success(conversation);
    }
}
