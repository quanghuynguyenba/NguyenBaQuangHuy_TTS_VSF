using Users.Domain;
using Xunit;

namespace Users.Tests.Domain;

public sealed class GuestTokenTests
{
    [Fact]
    public void New_produces_43_char_base64url_and_32_byte_hash()
    {
        var token = GuestToken.New();

        Assert.Equal(43, token.Value.Length);
        Assert.Equal(32, token.Hash.Length);
        Assert.DoesNotContain('+', token.Value);
        Assert.DoesNotContain('/', token.Value);
        Assert.DoesNotContain('=', token.Value);
    }

    [Fact]
    public void New_tokens_are_unique()
    {
        var a = GuestToken.New();
        var b = GuestToken.New();

        Assert.NotEqual(a.Value, b.Value);
        Assert.NotEqual(a.Hash, b.Hash);
    }

    [Fact]
    public void TryHash_matches_hash_from_New()
    {
        var token = GuestToken.New();

        var ok = GuestToken.TryHash(token.Value, out var hash);

        Assert.True(ok);
        Assert.Equal(token.Hash, hash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("too-short")]
    [InlineData("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa")]
    [InlineData("invalid!chars!invalid!chars!invalid!chars!!")]
    public void TryHash_rejects_null_empty_wrong_length_and_invalid_chars(string? input)
    {
        var ok = GuestToken.TryHash(input, out var hash);

        Assert.False(ok);
        Assert.Empty(hash);
    }
}
