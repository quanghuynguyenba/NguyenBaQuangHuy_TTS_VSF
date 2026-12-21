using Shared.Kernel;

namespace Conversations.Domain;

public sealed record TripContext
{
    public const string PilotDestination = "Hà Nội";
    public const int MinDurationDays = 1;
    public const int MaxDurationDays = 14;
    public const long MinBudgetVnd = 100_000;
    public const long MaxBudgetVnd = 1_000_000_000;
    public const int MaxPartySize = 50;
    public const int MaxClarificationRounds = 2;

    private static readonly HashSet<string> ValidSlotNames = new(StringComparer.Ordinal)
    {
        "destination",
        "duration",
        "budget",
        "party",
    };

    private TripContext()
    {
        AssumedSlots = [];
    }

    private TripContext(
        string? destination,
        int? durationDays,
        long? budgetVnd,
        PartyType? partyType,
        int? partySize,
        int clarificationRounds,
        TripContextStatus status,
        IReadOnlyList<string> assumedSlots)
    {
        Destination = destination;
        DurationDays = durationDays;
        BudgetVnd = budgetVnd;
        PartyType = partyType;
        PartySize = partySize;
        ClarificationRounds = clarificationRounds;
        Status = status;
        AssumedSlots = assumedSlots;
    }

    public string? Destination { get; private set; }

    public int? DurationDays { get; private set; }

    public long? BudgetVnd { get; private set; }

    public PartyType? PartyType { get; private set; }

    public int? PartySize { get; private set; }

    public int ClarificationRounds { get; private set; }

    public TripContextStatus Status { get; private set; }

    public IReadOnlyList<string> AssumedSlots { get; private set; }

    public static Result<TripContext> Create(
        string? destination,
        int? durationDays,
        long? budgetVnd,
        PartyType? partyType,
        int? partySize,
        int clarificationRounds,
        TripContextStatus status,
        IReadOnlyList<string>? assumedSlots)
    {
        if (destination is not null && !string.Equals(destination, PilotDestination, StringComparison.Ordinal))
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (durationDays is < MinDurationDays or > MaxDurationDays)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (budgetVnd is < MinBudgetVnd or > MaxBudgetVnd)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (partyType == Domain.PartyType.Solo && partySize != 1)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (partyType == Domain.PartyType.Group && partySize is < 2 or > MaxPartySize)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (partyType is null && partySize is not null)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (clarificationRounds is < 0 or > MaxClarificationRounds)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        var hasAllSlots = destination is not null
            && durationDays is not null
            && budgetVnd is not null
            && partyType is not null;

        if (status == TripContextStatus.Ready && !hasAllSlots)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        if (status == TripContextStatus.Collecting && hasAllSlots)
        {
            return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
        }

        var slots = assumedSlots ?? [];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var slot in slots)
        {
            if (!ValidSlotNames.Contains(slot) || !seen.Add(slot))
            {
                return Result<TripContext>.Failure(ConversationErrors.InvalidTripContext);
            }
        }

        return Result<TripContext>.Success(new TripContext(
            destination,
            durationDays,
            budgetVnd,
            partyType,
            partySize,
            clarificationRounds,
            status,
            slots.ToArray()));
    }
}
