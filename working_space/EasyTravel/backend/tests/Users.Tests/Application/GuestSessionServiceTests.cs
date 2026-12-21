using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Users.Application;
using Users.Domain;
using Xunit;

namespace Users.Tests.Application;

public sealed class GuestSessionServiceTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 21, 7, 0, 0, TimeSpan.Zero);

    private static (GuestSessionService Service, InMemoryGuestSessionStore Store, FakeTimeProvider Time) CreateSut(
        int lifetimeDays = 30)
    {
        var store = new InMemoryGuestSessionStore();
        var time = new FakeTimeProvider(Start);
        var options = Options.Create(new GuestSessionOptions { LifetimeDays = lifetimeDays });
        return (new GuestSessionService(store, time, options), store, time);
    }

    [Fact]
    public async Task Ensure_creates_new_session_when_no_token()
    {
        var (service, store, _) = CreateSut();

        var issue = await service.EnsureAsync(null, CancellationToken.None);

        Assert.True(issue.Created);
        Assert.NotNull(issue.NewToken);
        Assert.Equal(43, issue.NewToken.Length);
        Assert.Single(store.Sessions);
        Assert.Equal(1, store.SaveCalls);
    }

    [Fact]
    public async Task Ensure_returns_existing_active_session_without_saving()
    {
        var (service, store, _) = CreateSut();
        var first = await service.EnsureAsync(null, CancellationToken.None);
        var savesBefore = store.SaveCalls;

        var second = await service.EnsureAsync(first.NewToken, CancellationToken.None);

        Assert.False(second.Created);
        Assert.Null(second.NewToken);
        Assert.Equal(first.Session.Id, second.Session.Id);
        Assert.Single(store.Sessions);
        Assert.Equal(savesBefore, store.SaveCalls);
    }

    [Fact]
    public async Task Ensure_creates_new_when_token_expired_or_unknown_or_malformed()
    {
        var (service, store, time) = CreateSut(lifetimeDays: 30);

        var malformed = await service.EnsureAsync("not-a-valid-token", CancellationToken.None);
        Assert.True(malformed.Created);

        var unknown = await service.EnsureAsync(GuestToken.New().Value, CancellationToken.None);
        Assert.True(unknown.Created);

        time.Advance(TimeSpan.FromDays(31));
        var expired = await service.EnsureAsync(unknown.NewToken, CancellationToken.None);
        Assert.True(expired.Created);
        Assert.NotEqual(unknown.Session.Id, expired.Session.Id);
        Assert.Equal(3, store.Sessions.Count);
    }

    [Fact]
    public async Task Authenticate_returns_null_without_store_call_for_malformed_token()
    {
        var (service, store, _) = CreateSut();

        var auth = await service.AuthenticateAsync("bad-token", CancellationToken.None);

        Assert.Null(auth);
        Assert.Equal(0, store.FindCalls);
    }

    [Fact]
    public async Task Ensure_renews_when_less_than_half_left()
    {
        var (service, store, time) = CreateSut(lifetimeDays: 30);
        var first = await service.EnsureAsync(null, CancellationToken.None);
        var savesBefore = store.SaveCalls;

        time.Advance(TimeSpan.FromDays(20));
        var second = await service.EnsureAsync(first.NewToken, CancellationToken.None);

        Assert.False(second.Created);
        Assert.Null(second.NewToken);
        Assert.Equal(first.Session.Id, second.Session.Id);
        Assert.Equal(savesBefore + 1, store.SaveCalls);
        Assert.Equal(Start + TimeSpan.FromDays(50), second.Session.ExpiresAt);
    }

    [Fact]
    public async Task Authenticate_renews_when_less_than_half_left()
    {
        var (service, store, time) = CreateSut(lifetimeDays: 30);
        var issue = await service.EnsureAsync(null, CancellationToken.None);
        var savesBefore = store.SaveCalls;

        time.Advance(TimeSpan.FromDays(20));
        var auth = await service.AuthenticateAsync(issue.NewToken, CancellationToken.None);

        Assert.NotNull(auth);
        Assert.True(auth.Renewed);
        Assert.Equal(savesBefore + 1, store.SaveCalls);
        Assert.Equal(Start + TimeSpan.FromDays(50), auth.Session.ExpiresAt);
    }

    [Fact]
    public async Task Authenticate_does_not_save_when_more_than_half_left()
    {
        var (service, store, time) = CreateSut(lifetimeDays: 30);
        var issue = await service.EnsureAsync(null, CancellationToken.None);
        var savesBefore = store.SaveCalls;

        time.Advance(TimeSpan.FromDays(10));
        var auth = await service.AuthenticateAsync(issue.NewToken, CancellationToken.None);

        Assert.NotNull(auth);
        Assert.False(auth.Renewed);
        Assert.Equal(savesBefore, store.SaveCalls);
    }
}
