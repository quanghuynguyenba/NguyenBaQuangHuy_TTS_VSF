using Users.Application;
using Users.Domain;

namespace Users.Tests.Application;

internal sealed class InMemoryGuestSessionStore : IGuestSessionStore
{
    public List<GuestSession> Sessions { get; } = [];

    public int FindCalls { get; private set; }

    public int SaveCalls { get; private set; }

    public Task<GuestSession?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken ct)
    {
        FindCalls++;
        var match = Sessions.SingleOrDefault(s => s.TokenHash.AsSpan().SequenceEqual(tokenHash));
        return Task.FromResult(match);
    }

    public void Add(GuestSession session) => Sessions.Add(session);

    public Task SaveChangesAsync(CancellationToken ct)
    {
        SaveCalls++;
        return Task.CompletedTask;
    }
}
