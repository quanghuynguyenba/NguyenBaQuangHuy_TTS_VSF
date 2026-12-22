using KB.Domain.Places;
using Microsoft.EntityFrameworkCore;

namespace KB.Infrastructure.Persistence;

public sealed class KbDbContext(DbContextOptions<KbDbContext> options) : DbContext(options)
{
    public const string SchemaName = "kb";
    public const string MigrationsHistoryTableName = "__ef_migrations_history";

    public DbSet<Place> Places => Set<Place>();
    public DbSet<Narration> Narrations => Set<Narration>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new PlaceConfiguration());
        modelBuilder.ApplyConfiguration(new NarrationConfiguration());
    }
}
