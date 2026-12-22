using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using KB.Application.Import;

namespace KB.Infrastructure.Import;

public sealed class FileSystemKbDatasetSource : IKbDatasetSource
{
    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    private static readonly JsonSerializerOptions ReadOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Disallow,
    };

    private static readonly JsonSerializerOptions WriteOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public async Task<KbDataset> ReadAsync(string directory, CancellationToken ct)
    {
        var fullRoot = Path.GetFullPath(directory);
        var issues = new List<ValidationIssue>();
        var places = new List<PlaceDto>();
        var narrations = new List<NarrationDto>();
        var contents = new Dictionary<string, string>(StringComparer.Ordinal);

        var placesPath = Path.Combine(fullRoot, "places.json");
        if (!File.Exists(placesPath))
        {
            issues.Add(new("places.json", "Không tìm thấy file places.json."));
        }
        else
        {
            try
            {
                var json = await File.ReadAllTextAsync(placesPath, StrictUtf8, ct);
                places = JsonSerializer.Deserialize<List<PlaceDto>>(json, ReadOptions) ?? [];
            }
            catch (JsonException ex)
            {
                issues.Add(new("places.json", $"dòng {ex.LineNumber + 1}, cột {ex.BytePositionInLine + 1}: {ex.Message}"));
            }
            catch (DecoderFallbackException)
            {
                issues.Add(new("places.json", "File không phải UTF-8 hợp lệ."));
            }
        }

        var narrationsPath = Path.Combine(fullRoot, "narrations.json");
        if (!File.Exists(narrationsPath))
        {
            issues.Add(new("narrations.json", "Không tìm thấy file narrations.json."));
        }
        else
        {
            try
            {
                var json = await File.ReadAllTextAsync(narrationsPath, StrictUtf8, ct);
                narrations = JsonSerializer.Deserialize<List<NarrationDto>>(json, ReadOptions) ?? [];
            }
            catch (JsonException ex)
            {
                issues.Add(new("narrations.json", $"dòng {ex.LineNumber + 1}, cột {ex.BytePositionInLine + 1}: {ex.Message}"));
            }
            catch (DecoderFallbackException)
            {
                issues.Add(new("narrations.json", "File không phải UTF-8 hợp lệ."));
            }
        }

        for (var i = 0; i < narrations.Count; i++)
        {
            var n = narrations[i];
            if (string.IsNullOrWhiteSpace(n.ContentFile))
            {
                continue;
            }

            var resolved = Path.GetFullPath(Path.Combine(fullRoot, n.ContentFile));
            var rootPrefix = fullRoot.EndsWith(Path.DirectorySeparatorChar)
                ? fullRoot
                : fullRoot + Path.DirectorySeparatorChar;
            if (!resolved.StartsWith(rootPrefix, StringComparison.OrdinalIgnoreCase))
            {
                issues.Add(new($"narrations[{i}].contentFile", "Đường dẫn file thuyết minh không được thoát khỏi thư mục dataset."));
                continue;
            }

            if (!File.Exists(resolved))
            {
                issues.Add(new($"narrations[{i}].contentFile", $"Không tìm thấy file \"{n.ContentFile}\"."));
                continue;
            }

            try
            {
                var text = await File.ReadAllTextAsync(resolved, StrictUtf8, ct);
                if (!string.IsNullOrEmpty(n.Slug))
                {
                    contents[n.Slug] = text;
                }
            }
            catch (DecoderFallbackException)
            {
                issues.Add(new($"narrations[{i}].contentFile", $"File \"{n.ContentFile}\" không phải UTF-8 hợp lệ."));
            }
        }

        return new KbDataset(places, narrations, contents, issues);
    }

    public async Task WritePlacesAsync(string directory, IReadOnlyList<PlaceDto> places, CancellationToken ct)
    {
        var fullRoot = Path.GetFullPath(directory);
        var placesPath = Path.Combine(fullRoot, "places.json");
        var tempPath = placesPath + ".tmp";

        var json = JsonSerializer.Serialize(places, WriteOptions) + Environment.NewLine;
        await File.WriteAllTextAsync(tempPath, json, StrictUtf8, ct);
        File.Move(tempPath, placesPath, overwrite: true);
    }
}
