using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Unicode;
using KB.Application.Import;
using KB.Domain.Places;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KB.Infrastructure.Persistence;

public sealed class PlaceConfiguration : IEntityTypeConfiguration<Place>
{
    private static readonly (string Key, DayOfWeek Day)[] DayKeys =
    [
        ("mon", DayOfWeek.Monday),
        ("tue", DayOfWeek.Tuesday),
        ("wed", DayOfWeek.Wednesday),
        ("thu", DayOfWeek.Thursday),
        ("fri", DayOfWeek.Friday),
        ("sat", DayOfWeek.Saturday),
        ("sun", DayOfWeek.Sunday),
    ];

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };

    public void Configure(EntityTypeBuilder<Place> builder)
    {
        builder.ToTable("places");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Id).HasColumnName("id");
        builder.Property(p => p.Slug).HasColumnName("slug").HasMaxLength(100).IsRequired();
        builder.HasIndex(p => p.Slug).IsUnique();

        builder.Property(p => p.Name).HasColumnName("name").HasMaxLength(200).IsRequired();
        builder.Property(p => p.Aliases).HasColumnName("aliases").HasColumnType("text[]").IsRequired();

        builder.Property(p => p.Category)
            .HasColumnName("category")
            .HasMaxLength(30)
            .HasConversion(
                c => c.ToSnakeCase(),
                s => ParseCategory(s))
            .IsRequired();

        builder.Property(p => p.Area).HasColumnName("area").HasMaxLength(50).IsRequired();
        builder.Property(p => p.Ward).HasColumnName("ward").HasMaxLength(100);
        builder.Property(p => p.Address).HasColumnName("address").HasMaxLength(300).IsRequired();
        builder.Property(p => p.Lat).HasColumnName("lat").IsRequired();
        builder.Property(p => p.Lng).HasColumnName("lng").IsRequired();

        builder.Property(p => p.LocationSource)
            .HasColumnName("location_source")
            .HasMaxLength(10)
            .HasConversion(
                s => s.ToApiValue(),
                v => ParseLocationSource(v))
            .IsRequired();

        builder.Property(p => p.OpeningHours)
            .HasColumnName("opening_hours")
            .HasColumnType("jsonb")
            .HasConversion(
                h => SerializeOpeningHours(h),
                s => DeserializeOpeningHours(s))
            .IsRequired(false);

        builder.Property(p => p.OpeningHoursNote).HasColumnName("opening_hours_note").HasMaxLength(300);

        builder.OwnsOne(p => p.Price, price =>
        {
            price.Property(x => x.MinVnd).HasColumnName("price_min_vnd");
            price.Property(x => x.MaxVnd).HasColumnName("price_max_vnd");
            price.Property(x => x.Note).HasColumnName("price_note").HasMaxLength(200);
        });

        builder.Property(p => p.TypicalVisitMinutes).HasColumnName("typical_visit_minutes");
        builder.Property(p => p.Indoor).HasColumnName("indoor");
        builder.Property(p => p.Description).HasColumnName("description").HasMaxLength(2000).IsRequired();
        builder.Property(p => p.Tags).HasColumnName("tags").HasColumnType("text[]").IsRequired();

        builder.Property(p => p.Sources)
            .HasColumnName("sources")
            .HasColumnType("jsonb")
            .HasConversion(
                s => JsonSerializer.Serialize(s, JsonOptions),
                s => JsonSerializer.Deserialize<SourceRef[]>(s, JsonOptions) ?? Array.Empty<SourceRef>())
            .Metadata.SetValueComparer(new ValueComparer<SourceRef[]>(
                (a, b) => JsonSerializer.Serialize(a, JsonOptions) == JsonSerializer.Serialize(b, JsonOptions),
                v => JsonSerializer.Serialize(v, JsonOptions).GetHashCode(StringComparison.Ordinal),
                v => v.ToArray()));

        builder.OwnsOne(p => p.Verification, v =>
        {
            v.Property(x => x.Status)
                .HasColumnName("verification_status")
                .HasMaxLength(12)
                .HasConversion(
                    s => s.ToApiValue(),
                    s => ParseVerificationStatus(s))
                .IsRequired();
            v.Property(x => x.VerifiedAt).HasColumnName("verified_at");
            v.Property(x => x.VerifiedBy).HasColumnName("verified_by").HasMaxLength(100);
        });
        builder.Navigation(p => p.Verification).IsRequired();

        builder.Property(p => p.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(p => p.ContentHash).HasColumnName("content_hash").HasColumnType("char(64)").IsRequired();
        builder.Property(p => p.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(p => p.UpdatedAt).HasColumnName("updated_at").IsRequired();

        builder.HasIndex(p => new { p.Category, p.IsActive }).HasDatabaseName("ix_places_category_active");
    }

    internal static string? SerializeOpeningHours(OpeningHours hours)
    {
        if (!hours.IsKnown)
        {
            return null;
        }

        var dict = new Dictionary<string, string[]>(StringComparer.Ordinal);
        foreach (var (key, day) in DayKeys)
        {
            dict[key] = hours.Week.TryGetValue(day, out var ranges)
                ? ranges.Select(r => r.ToString()).ToArray()
                : [];
        }

        return JsonSerializer.Serialize(dict, JsonOptions);
    }

    internal static OpeningHours DeserializeOpeningHours(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return OpeningHours.Unknown;
        }

        var dict = JsonSerializer.Deserialize<Dictionary<string, IReadOnlyList<string>>>(json, JsonOptions);
        return KbDatasetValidator.TryParseOpeningHours(dict) ?? OpeningHours.Unknown;
    }

    internal static PlaceCategory ParseCategory(string s) =>
        PlaceEnumMapping.TryParseCategory(s, out var c) ? c : PlaceCategory.HistoricSite;

    internal static LocationSource ParseLocationSource(string s) =>
        PlaceEnumMapping.TryParseLocationSource(s, out var src) ? src : LocationSource.Manual;

    internal static VerificationStatus ParseVerificationStatus(string s) =>
        PlaceEnumMapping.TryParseVerificationStatus(s, out var st) ? st : VerificationStatus.Unverified;
}
