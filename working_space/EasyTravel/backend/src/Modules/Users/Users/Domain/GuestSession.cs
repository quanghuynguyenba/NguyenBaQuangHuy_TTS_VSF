namespace Users.Domain;

public sealed class GuestSession
{
    private GuestSession()
    {
        TokenHash = [];
    }

    private GuestSession(Guid id, byte[] tokenHash, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        Id = id;
        TokenHash = tokenHash;
        CreatedAt = createdAt;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private set; }

    public byte[] TokenHash { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }

    public static GuestSession Create(byte[] tokenHash, DateTimeOffset now, TimeSpan lifetime)
    {
        ArgumentNullException.ThrowIfNull(tokenHash);
        if (tokenHash.Length != GuestToken.ByteLength)
        {
            throw new ArgumentException($"Token hash must be {GuestToken.ByteLength} bytes.", nameof(tokenHash));
        }

        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Lifetime must be greater than zero.");
        }

        return new GuestSession(Guid.CreateVersion7(now), tokenHash, now, now + lifetime);
    }

    public bool IsActive(DateTimeOffset now) => now < ExpiresAt;

    public bool ShouldRenew(DateTimeOffset now, TimeSpan lifetime) =>
        IsActive(now) && ExpiresAt - now < lifetime / 2;

    public void Renew(DateTimeOffset now, TimeSpan lifetime)
    {
        if (lifetime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetime), "Lifetime must be greater than zero.");
        }

        ExpiresAt = now + lifetime;
    }
}
