using Users.Domain;
using Xunit;

namespace Users.Tests.Domain;

public sealed class GuestSessionTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 7, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    [Fact]
    public void Create_sets_expiry_from_lifetime()
    {
        var hash = new byte[32];
        var session = GuestSession.Create(hash, Now, Lifetime);

        Assert.NotEqual(Guid.Empty, session.Id);
        Assert.Equal(hash, session.TokenHash);
        Assert.Equal(Now, session.CreatedAt);
        Assert.Equal(Now + Lifetime, session.ExpiresAt);
    }

    [Fact]
    public void Create_rejects_invalid_hash_or_lifetime()
    {
        Assert.Throws<ArgumentException>(() => GuestSession.Create(new byte[16], Now, Lifetime));
        Assert.Throws<ArgumentOutOfRangeException>(() => GuestSession.Create(new byte[32], Now, TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>(() => GuestSession.Create(new byte[32], Now, TimeSpan.FromSeconds(-1)));
    }

    [Fact]
    public void Is_inactive_at_exact_expiry()
    {
        var session = GuestSession.Create(new byte[32], Now, Lifetime);

        Assert.True(session.IsActive(session.ExpiresAt - TimeSpan.FromTicks(1)));
        Assert.False(session.IsActive(session.ExpiresAt));
        Assert.False(session.IsActive(session.ExpiresAt + TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void Should_renew_only_when_less_than_half_lifetime_left()
    {
        var session = GuestSession.Create(new byte[32], Now, Lifetime);

        Assert.False(session.ShouldRenew(Now + TimeSpan.FromDays(15), Lifetime));
        Assert.True(session.ShouldRenew(Now + TimeSpan.FromDays(15) + TimeSpan.FromSeconds(1), Lifetime));
        Assert.False(session.ShouldRenew(session.ExpiresAt, Lifetime));
    }

    [Fact]
    public void Renew_extends_expiry_from_now()
    {
        var session = GuestSession.Create(new byte[32], Now, Lifetime);
        var later = Now + TimeSpan.FromDays(20);

        session.Renew(later, Lifetime);

        Assert.Equal(later + Lifetime, session.ExpiresAt);
    }
}
