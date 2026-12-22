using KB;
using KB.Application.Import;
using KB.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Host.Tests;

public sealed class KbImportIntegrationTests(EasyTravelApiFactory factory)
    : IClassFixture<EasyTravelApiFactory>
{
    private static string FindDatasetDir()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "data", "kb", "hanoi");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Could not locate data/kb/hanoi directory.");
    }

    [Fact]
    public async Task Import_twice_is_idempotent_and_stats_pass_on_postgres()
    {
        await KBModule.ApplyMigrationsAsync(factory.Services);
        var dir = FindDatasetDir();

        using (var scope = factory.Services.CreateScope())
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportKbDatasetHandler>();
            var first = await handler.HandleAsync(dir, CancellationToken.None);
            Assert.True(first.IsSuccess, string.Join('\n', handler.LastIssues.Select(i => $"{i.Path}: {i.Message}")));
            Assert.True(first.Value.Created >= 30);
            Assert.True(first.Value.NarrationsCreated >= 10);
        }

        using (var scope = factory.Services.CreateScope())
        {
            var handler = scope.ServiceProvider.GetRequiredService<ImportKbDatasetHandler>();
            var second = await handler.HandleAsync(dir, CancellationToken.None);
            Assert.True(second.IsSuccess);
            Assert.Equal(0, second.Value.Created);
            Assert.Equal(0, second.Value.Updated);
            Assert.Equal(0, second.Value.Deactivated);
            Assert.Equal(0, second.Value.NarrationsCreated);
            Assert.Equal(0, second.Value.NarrationsUpdated);

            var stats = await scope.ServiceProvider.GetRequiredService<KbStatsQuery>().HandleAsync(CancellationToken.None);
            Assert.True(stats.MeetsAllThresholds, string.Join('\n', stats.Checks.Where(c => !c.Passed).Select(c => $"{c.Name}: {c.Actual}")));
        }

        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<KbDbContext>();
            var place = await db.Places.AsNoTracking().FirstAsync(p => p.Slug == "hoang-thanh-thang-long");
            Assert.True(place.OpeningHours.IsKnown);
        }
    }

    [Fact]
    public async Task InitialKb_and_AddKnowledgeChunks_rollback_drop_tables()
    {
        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<KbDbContext>();
        var migrator = db.GetInfrastructure().GetRequiredService<IMigrator>();

        try
        {
            await migrator.MigrateAsync();
            Assert.True(await TableExistsAsync(db, "places"));
            Assert.True(await TableExistsAsync(db, "narrations"));
            Assert.True(await TableExistsAsync(db, "knowledge_chunks"));

            await migrator.MigrateAsync("20261222033713_InitialKb");
            Assert.True(await TableExistsAsync(db, "places"));
            Assert.False(await TableExistsAsync(db, "knowledge_chunks"));

            await migrator.MigrateAsync("0");
            Assert.False(await TableExistsAsync(db, "places"));
            Assert.False(await TableExistsAsync(db, "narrations"));
        }
        finally
        {
            await migrator.MigrateAsync();
        }
    }

    private static async Task<bool> TableExistsAsync(KbDbContext db, string tableName)
    {
        var matches = await db.Database
            .SqlQueryRaw<int>(
                """
                SELECT 1 AS "Value"
                FROM information_schema.tables
                WHERE table_schema = 'kb' AND table_name = {0}
                """,
                tableName)
            .ToListAsync();
        return matches.Count > 0;
    }
}
