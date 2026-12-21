using Conversations.Application.UseCases;
using Conversations.Domain;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace Conversations.Application.Tests;

public sealed class CreateAndGetConversationTests
{
    [Fact]
    public async Task Create_and_get_returns_conversation_for_owner()
    {
        var guestId = Guid.NewGuid();
        var repo = new InMemoryConversationRepository();
        var guest = new FakeGuestContext(guestId);
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero));

        var created = await new CreateConversationHandler(repo, guest, time).HandleAsync(CancellationToken.None);
        Assert.True(created.IsSuccess);

        var fetched = await new GetConversationHandler(repo, guest).HandleAsync(created.Value.Id, CancellationToken.None);
        Assert.True(fetched.IsSuccess);
        Assert.Equal(created.Value.Id, fetched.Value.Id);
    }

    [Fact]
    public async Task Get_returns_not_found_for_other_guest()
    {
        var repo = new InMemoryConversationRepository();
        var owner = new FakeGuestContext(Guid.NewGuid());
        var other = new FakeGuestContext(Guid.NewGuid());
        var time = new FakeTimeProvider();

        var created = await new CreateConversationHandler(repo, owner, time).HandleAsync(CancellationToken.None);
        var fetched = await new GetConversationHandler(repo, other).HandleAsync(created.Value.Id, CancellationToken.None);

        Assert.True(fetched.IsFailure);
        Assert.Equal(ConversationErrors.NotFound, fetched.Error);
    }
}
