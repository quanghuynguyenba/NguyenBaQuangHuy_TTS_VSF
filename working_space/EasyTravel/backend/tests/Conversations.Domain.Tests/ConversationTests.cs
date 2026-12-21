using Conversations.Domain;
using Xunit;

namespace Conversations.Domain.Tests;

public sealed class ConversationTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_initializes_empty_conversation()
    {
        var guestId = Guid.NewGuid();
        var conversation = Conversation.Create(guestId, Now);

        Assert.NotEqual(Guid.Empty, conversation.Id);
        Assert.Equal(guestId, conversation.GuestId);
        Assert.Null(conversation.Title);
        Assert.Empty(conversation.Messages);
        Assert.Equal(Now, conversation.CreatedAt);
        Assert.Equal(Now, conversation.UpdatedAt);
    }

    [Fact]
    public void AppendUserMessage_sets_title_from_first_message_and_truncates_at_80()
    {
        var conversation = Conversation.Create(Guid.NewGuid(), Now);
        var longText = "  " + string.Join(' ', Enumerable.Repeat("HaNoi", 30)) + "  ";

        var result = conversation.AppendUserMessage(longText, Now);

        Assert.True(result.IsSuccess);
        Assert.NotNull(conversation.Title);
        Assert.Equal(Conversation.MaxTitleLength, conversation.Title.Length);
        Assert.DoesNotContain("  ", conversation.Title);

        conversation.AppendUserMessage("Second message", Now.AddMinutes(1));
        Assert.Equal(Conversation.MaxTitleLength, conversation.Title.Length);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void AppendUserMessage_rejects_blank_or_over_4000_chars(string blank)
    {
        var conversation = Conversation.Create(Guid.NewGuid(), Now);

        Assert.True(conversation.AppendUserMessage(blank, Now).IsFailure);
        Assert.True(conversation.AppendUserMessage(new string('a', 4001), Now).IsFailure);
        Assert.Empty(conversation.Messages);
    }

    [Fact]
    public void Sequence_numbers_increment_monotonically()
    {
        var conversation = Conversation.Create(Guid.NewGuid(), Now);

        var m1 = conversation.AppendUserMessage("One", Now).Value;
        var m2 = conversation.AppendAssistantMessage("Two", Now.AddSeconds(1)).Value;
        var m3 = conversation.AppendUserMessage("Three", Now.AddSeconds(2)).Value;

        Assert.Equal(1, m1.SequenceNumber);
        Assert.Equal(2, m2.SequenceNumber);
        Assert.Equal(3, m3.SequenceNumber);
    }

    [Fact]
    public void IsOwnedBy_checks_guest_id()
    {
        var owner = Guid.NewGuid();
        var other = Guid.NewGuid();
        var conversation = Conversation.Create(owner, Now);

        Assert.True(conversation.IsOwnedBy(owner));
        Assert.False(conversation.IsOwnedBy(other));
    }
}
