using Microsoft.EntityFrameworkCore;
using Users.Domain;

namespace Users.Infrastructure.Persistence;

internal sealed class UsersDbContext(DbContextOptions<UsersDbContext> options) : DbContext(options)
{
    public const string SchemaName = "users";
    public const string MigrationsHistoryTableName = "__ef_migrations_history";

    public DbSet<GuestSession> GuestSessions => Set<GuestSession>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(SchemaName);
        modelBuilder.ApplyConfiguration(new GuestSessionConfiguration());
    }
}
