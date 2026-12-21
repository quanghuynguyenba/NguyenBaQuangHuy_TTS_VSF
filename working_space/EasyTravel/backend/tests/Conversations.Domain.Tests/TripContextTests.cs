using Conversations.Domain;
using Xunit;

namespace Conversations.Domain.Tests;

public sealed class TripContextTests
{
    [Fact]
    public void Create_accepts_valid_ready_context()
    {
        var result = TripContext.Create(
            "Hà Nội", 2, 3_000_000, PartyType.Solo, 1, 1, TripContextStatus.Ready, ["budget"]);

        Assert.True(result.IsSuccess);
        Assert.Equal("Hà Nội", result.Value.Destination);
        Assert.Equal(2, result.Value.DurationDays);
        Assert.Equal(3_000_000, result.Value.BudgetVnd);
        Assert.Equal(PartyType.Solo, result.Value.PartyType);
        Assert.Equal(1, result.Value.PartySize);
        Assert.Equal(["budget"], result.Value.AssumedSlots);
    }

    [Fact]
    public void Create_accepts_group_without_party_size()
    {
        var result = TripContext.Create(
            "Hà Nội", 2, null, PartyType.Group, null, 1, TripContextStatus.Collecting, []);

        Assert.True(result.IsSuccess);
        Assert.Equal(PartyType.Group, result.Value.PartyType);
        Assert.Null(result.Value.PartySize);
        Assert.Equal(TripContextStatus.Collecting, result.Value.Status);
    }

    [Theory]
    [InlineData(0, 1_000_000, PartyType.Solo, 1, 0)]
    [InlineData(15, 1_000_000, PartyType.Solo, 1, 0)]
    [InlineData(2, 99_999, PartyType.Solo, 1, 0)]
    [InlineData(2, 1_000_000_001, PartyType.Solo, 1, 0)]
    [InlineData(2, 1_000_000, PartyType.Solo, 2, 0)]
    [InlineData(2, 1_000_000, PartyType.Group, 1, 0)]
    [InlineData(2, 1_000_000, PartyType.Group, 51, 0)]
    [InlineData(2, 1_000_000, PartyType.Solo, 1, 3)]
    public void Create_rejects_out_of_range_values(
        int days, long budget, PartyType partyType, int size, int rounds)
    {
        var result = TripContext.Create(
            "Hà Nội", days, budget, partyType, size, rounds, TripContextStatus.Collecting, []);
        Assert.True(result.IsFailure);
        Assert.Equal(ConversationErrors.InvalidTripContext, result.Error);
    }

    [Fact]
    public void Create_rejects_ready_with_missing_slot()
    {
        var result = TripContext.Create(
            "Hà Nội", 2, null, PartyType.Solo, 1, 1, TripContextStatus.Ready, []);
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_rejects_collecting_when_all_slots_are_present()
    {
        var result = TripContext.Create(
            "Hà Nội", 2, 3_000_000, PartyType.Solo, 1, 1, TripContextStatus.Collecting, []);
        Assert.True(result.IsFailure);
        Assert.Equal(ConversationErrors.InvalidTripContext, result.Error);
    }

    [Fact]
    public void Create_rejects_non_pilot_destination()
    {
        var result = TripContext.Create(
            "Đà Lạt", 2, 1_000_000, PartyType.Solo, 1, 0, TripContextStatus.Collecting, []);
        Assert.True(result.IsFailure);
    }

    [Fact]
    public void Create_rejects_unknown_or_duplicate_assumed_slots()
    {
        Assert.True(TripContext.Create(
            "Hà Nội", 2, 1_000_000, PartyType.Solo, 1, 0, TripContextStatus.Ready, ["unknown"]).IsFailure);
        Assert.True(TripContext.Create(
            "Hà Nội", 2, 1_000_000, PartyType.Solo, 1, 0, TripContextStatus.Ready, ["budget", "budget"]).IsFailure);
    }

    [Fact]
    public void UpdateTripContext_sets_context_and_updated_at()
    {
        var start = new DateTimeOffset(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);
        var later = start.AddMinutes(5);
        var conversation = Conversation.Create(Guid.NewGuid(), start);
        var ctx = TripContext.Create(
            "Hà Nội", 2, 3_000_000, PartyType.Solo, 1, 0, TripContextStatus.Ready, []).Value;

        conversation.UpdateTripContext(ctx, later);

        Assert.Equal(ctx, conversation.TripContext);
        Assert.Equal(later, conversation.UpdatedAt);
    }
}
