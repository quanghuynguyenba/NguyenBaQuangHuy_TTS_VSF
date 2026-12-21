using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Users.Domain;

public readonly record struct GuestToken(string Value, byte[] Hash)
{
    public const int ByteLength = 32;
    public const int StringLength = 43;

    public static GuestToken New()
    {
        Span<byte> bytes = stackalloc byte[ByteLength];
        RandomNumberGenerator.Fill(bytes);
        var value = Base64Url.EncodeToString(bytes);
        var hash = SHA256.HashData(bytes);
        return new GuestToken(value, hash);
    }

    public static bool TryHash(string? value, out byte[] hash)
    {
        hash = [];
        if (string.IsNullOrEmpty(value) || value.Length != StringLength)
        {
            return false;
        }

        Span<byte> decoded = stackalloc byte[ByteLength + 1];
        if (Base64Url.DecodeFromUtf8(Encoding.ASCII.GetBytes(value), decoded, out _, out var written)
            != System.Buffers.OperationStatus.Done
            || written != ByteLength)
        {
            return false;
        }

        hash = SHA256.HashData(decoded[..ByteLength]);
        return true;
    }
}
