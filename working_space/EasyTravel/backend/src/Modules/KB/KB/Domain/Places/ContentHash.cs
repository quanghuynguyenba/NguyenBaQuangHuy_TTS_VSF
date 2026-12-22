using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace KB.Domain.Places;

public static class ContentHash
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false,
    };

    public static string Compute(object payload)
    {
        var json = JsonSerializer.Serialize(payload, Options);
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(json));
        return Convert.ToHexStringLower(bytes);
    }
}
