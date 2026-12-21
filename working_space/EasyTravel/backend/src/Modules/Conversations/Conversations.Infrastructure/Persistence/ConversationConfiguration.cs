using Conversations.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Conversations.Infrastructure.Persistence;

internal sealed class ConversationConfiguration : IEntityTypeConfiguration<Conversation>
{
    public void Configure(EntityTypeBuilder<Conversation> builder)
    {
        builder.ToTable("conversations");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .HasColumnName("id")
            .ValueGeneratedNever();

        builder.Property(x => x.GuestId)
            .HasColumnName("guest_id")
            .IsRequired();

        builder.Property(x => x.Title)
            .HasColumnName("title")
            .HasMaxLength(Conversation.MaxTitleLength);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.Property(x => x.UpdatedAt)
            .HasColumnName("updated_at")
            .HasColumnType("timestamptz")
            .IsRequired();

        builder.HasIndex(x => x.GuestId)
            .HasDatabaseName("ix_conversations_guest_id");

        builder.HasMany(x => x.Messages)
            .WithOne()
            .HasForeignKey(m => m.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(x => x.Messages)
            .UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.OwnsOne(x => x.TripContext, owned =>
        {
            owned.ToJson("trip_context");
            owned.Property(t => t.Destination).HasJsonPropertyName("destination");
            owned.Property(t => t.DurationDays).HasJsonPropertyName("durationDays");
            owned.Property(t => t.BudgetVnd).HasJsonPropertyName("budgetVnd");
            owned.Property(t => t.PartyType).HasJsonPropertyName("partyType").HasConversion<string>();
            owned.Property(t => t.PartySize).HasJsonPropertyName("partySize");
            owned.Property(t => t.ClarificationRounds).HasJsonPropertyName("clarificationRounds");
            owned.Property(t => t.Status).HasJsonPropertyName("status").HasConversion<string>();
            owned.Property(t => t.AssumedSlots).HasJsonPropertyName("assumedSlots");
        });
    }
}
