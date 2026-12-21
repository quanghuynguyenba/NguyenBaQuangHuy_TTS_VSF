using Microsoft.Extensions.Options;
using Users.Domain;

namespace Users.Application;

public sealed record GuestSessionIssue(GuestSession Session, string? NewToken, bool Created);

public sealed record GuestSessionAuthentication(GuestSession Session, bool Renewed);

public sealed class GuestSessionService(
    IGuestSessionStore store,
    TimeProvider time,
    IOptions<GuestSessionOptions> options)
{
    public async Task<GuestSessionIssue> EnsureAsync(string? existingToken, CancellationToken ct)
    {
        var now = time.GetUtcNow();
        var lifetime = options.Value.Lifetime;

        if (GuestToken.TryHash(existingToken, out var hash))
        {
            var existing = await store.FindByTokenHashAsync(hash, ct);
            if (existing is not null && existing.IsActive(now))
            {
                if (existing.ShouldRenew(now, lifetime))
                {
                    existing.Renew(now, lifetime);
                    await store.SaveChangesAsync(ct);
                }

                return new GuestSessionIssue(existing, NewToken: null, Created: false);
            }
        }

        var token = GuestToken.New();
        var created = GuestSession.Create(token.Hash, now, lifetime);
        store.Add(created);
        await store.SaveChangesAsync(ct);

        return new GuestSessionIssue(created, token.Value, Created: true);
    }

    public async Task<GuestSessionAuthentication?> AuthenticateAsync(string? token, CancellationToken ct)
    {
        if (!GuestToken.TryHash(token, out var hash))
        {
            return null;
        }

        var session = await store.FindByTokenHashAsync(hash, ct);
        if (session is null)
        {
            return null;
        }

        var now = time.GetUtcNow();
        if (!session.IsActive(now))
        {
            return null;
        }

        var lifetime = options.Value.Lifetime;
        var renewed = false;
        if (session.ShouldRenew(now, lifetime))
        {
            session.Renew(now, lifetime);
            await store.SaveChangesAsync(ct);
            renewed = true;
        }

        return new GuestSessionAuthentication(session, renewed);
    }
}
