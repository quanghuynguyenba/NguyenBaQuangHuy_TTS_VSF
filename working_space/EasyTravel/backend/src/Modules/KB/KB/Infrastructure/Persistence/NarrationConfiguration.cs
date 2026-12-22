using System.Text.Json;
using KB.Domain.Places;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace KB.Infrastructure.Persistence;

public sealed class NarrationConfiguration : IEntityTypeConfiguration<Narration>
{
    public void Configure(EntityTypeBuilder<Narration> builder)
    {
        builder.ToTable("narrations");
        builder.HasKey(n => n.Id);

        builder.Property(n => n.Id).HasColumnName("id");
        builder.Property(n => n.Slug).HasColumnName("slug").HasMaxLength(100).IsRequired();
        builder.HasIndex(n => n.Slug).IsUnique();

        builder.Property(n => n.PlaceId).HasColumnName("place_id").IsRequired();
        builder.HasIndex(n => n.PlaceId).HasDatabaseName("ix_narrations_place_id");

        builder.HasOne<Place>()
            .WithMany()
            .HasForeignKey(n => n.PlaceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(n => n.Title).HasColumnName("title").HasMaxLength(200).IsRequired();
        builder.Property(n => n.Content).HasColumnName("content").HasMaxLength(3000).IsRequired();
        builder.Property(n => n.WordCount).HasColumnName("word_count").IsRequired();

        builder.Property(n => n.Sources)
            .HasColumnName("sources")
            .HasColumnType("jsonb")
            .HasConversion(
                s => JsonSerializer.Serialize(s, PlaceConfiguration.JsonOptions),
                s => JsonSerializer.Deserialize<SourceRef[]>(s, PlaceConfiguration.JsonOptions) ?? Array.Empty<SourceRef>())
            .Metadata.SetValueComparer(new ValueComparer<SourceRef[]>(
                (a, b) => JsonSerializer.Serialize(a, PlaceConfiguration.JsonOptions) == JsonSerializer.Serialize(b, PlaceConfiguration.JsonOptions),
                v => JsonSerializer.Serialize(v, PlaceConfiguration.JsonOptions).GetHashCode(StringComparison.Ordinal),
                v => v.ToArray()));

        builder.OwnsOne(n => n.Verification, v =>
        {
            v.Property(x => x.Status)
                .HasColumnName("verification_status")
                .HasMaxLength(12)
                .HasConversion(
                    s => s.ToApiValue(),
                    s => PlaceConfiguration.ParseVerificationStatus(s))
                .IsRequired();
            v.Property(x => x.VerifiedAt).HasColumnName("verified_at");
            v.Property(x => x.VerifiedBy).HasColumnName("verified_by").HasMaxLength(100);
        });
        builder.Navigation(n => n.Verification).IsRequired();

        builder.Property(n => n.IsActive).HasColumnName("is_active").IsRequired();
        builder.Property(n => n.ContentHash).HasColumnName("content_hash").HasColumnType("char(64)").IsRequired();
        builder.Property(n => n.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(n => n.UpdatedAt).HasColumnName("updated_at").IsRequired();
    }
}
