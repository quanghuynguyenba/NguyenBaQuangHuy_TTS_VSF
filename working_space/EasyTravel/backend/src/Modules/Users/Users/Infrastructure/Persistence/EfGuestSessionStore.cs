using Microsoft.EntityFrameworkCore;
using Users.Application;
using Users.Domain;

namespace Users.Infrastructure.Persistence;

internal sealed class EfGuestSessionStore(UsersDbContext dbContext) : IGuestSessionStore
{
    public Task<GuestSession?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken ct) =>
        dbContext.GuestSessions.SingleOrDefaultAsync(x => x.TokenHash == tokenHash, ct);

    public void Add(GuestSession session) =>
        dbContext.GuestSessions.Add(session);

    public Task SaveChangesAsync(CancellationToken ct) =>
        dbContext.SaveChangesAsync(ct);
}
