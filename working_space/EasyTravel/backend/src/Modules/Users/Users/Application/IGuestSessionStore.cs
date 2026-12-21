using Users.Domain;

namespace Users.Application;

public interface IGuestSessionStore
{
    Task<GuestSession?> FindByTokenHashAsync(byte[] tokenHash, CancellationToken ct);

    void Add(GuestSession session);

    Task SaveChangesAsync(CancellationToken ct);
}
