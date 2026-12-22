using KB.Application.Maps;
using Microsoft.Extensions.Time.Testing;
using Xunit;

namespace KB.Tests.Maps;

public sealed class GoongCircuitBreakerTests
{
    [Theory]
    [InlineData(ProviderFailureKind.Auth, "auth")]
    [InlineData(ProviderFailureKind.Quota, "quota")]
    public void Auth_and_quota_open_for_30_minutes(ProviderFailureKind kind, string expectedReason)
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        var reason = breaker.RecordFailure(kind);

        Assert.Equal(expectedReason, reason);
        Assert.True(breaker.IsOpen);
        time.Advance(TimeSpan.FromMinutes(29));
        Assert.True(breaker.IsOpen);
        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public void Rate_limited_opens_for_1_minute()
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        Assert.Equal("rate_limited", breaker.RecordFailure(ProviderFailureKind.RateLimited));
        Assert.True(breaker.IsOpen);
        time.Advance(TimeSpan.FromSeconds(59));
        Assert.True(breaker.IsOpen);
        time.Advance(TimeSpan.FromSeconds(1));
        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public void Three_consecutive_transient_failures_open_for_3_minutes()
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        Assert.Null(breaker.RecordFailure(ProviderFailureKind.Transient));
        Assert.Null(breaker.RecordFailure(ProviderFailureKind.Transient));
        Assert.False(breaker.IsOpen);

        Assert.Equal("transient", breaker.RecordFailure(ProviderFailureKind.Transient));
        Assert.True(breaker.IsOpen);

        time.Advance(TimeSpan.FromMinutes(3));
        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public void Success_resets_transient_counter()
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        breaker.RecordFailure(ProviderFailureKind.Transient);
        breaker.RecordFailure(ProviderFailureKind.Transient);
        breaker.RecordSuccess();
        breaker.RecordFailure(ProviderFailureKind.Transient);

        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public void Transient_counter_expires_after_2_minutes()
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        breaker.RecordFailure(ProviderFailureKind.Transient);
        breaker.RecordFailure(ProviderFailureKind.Transient);
        time.Advance(TimeSpan.FromMinutes(3));
        breaker.RecordFailure(ProviderFailureKind.Transient);

        Assert.False(breaker.IsOpen);
    }

    [Theory]
    [InlineData(ProviderFailureKind.NotFound)]
    [InlineData(ProviderFailureKind.BadRequest)]
    public void Not_found_and_bad_request_do_not_count(ProviderFailureKind kind)
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        for (var i = 0; i < 5; i++)
        {
            Assert.Null(breaker.RecordFailure(kind));
        }

        Assert.False(breaker.IsOpen);
    }

    [Fact]
    public void Half_open_after_expiry()
    {
        var time = new FakeTimeProvider();
        var breaker = new GoongCircuitBreaker(time);

        breaker.RecordFailure(ProviderFailureKind.RateLimited);
        Assert.True(breaker.IsOpen);

        time.Advance(TimeSpan.FromMinutes(1));
        Assert.False(breaker.IsOpen);
        Assert.Null(breaker.OpenReason);
    }
}
