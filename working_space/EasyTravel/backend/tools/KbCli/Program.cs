using KB;
using KB.Application.Import;
using KB.Application.Knowledge;
using KB.Infrastructure.Import;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace KbCli;

internal static class Program
{
    public static async Task<int> Main(string[] args)
    {
        if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
        {
            PrintUsage();
            return args.Length == 0 ? 64 : 0;
        }

        var command = args[0].ToLowerInvariant();
        switch (command)
        {
            case "validate":
                if (args.Length < 2)
                {
                    PrintUsage();
                    return 64;
                }

                return await RunValidateAsync(args[1]);

            case "geocode":
                if (args.Length < 2)
                {
                    PrintUsage();
                    return 64;
                }

                return await RunGeocodeAsync(args[1]);

            case "import":
                if (args.Length < 2)
                {
                    PrintUsage();
                    return 64;
                }

                return await RunImportAsync(args[1]);

            case "stats":
                return await RunStatsAsync();

            case "index":
                return await RunIndexAsync();

            default:
                Console.Error.WriteLine($"Unknown command: {args[0]}");
                PrintUsage();
                return 64;
        }
    }

    private static async Task<int> RunValidateAsync(string dir)
    {
        var source = new FileSystemKbDatasetSource();
        var validator = new KbDatasetValidator();
        var dataset = await source.ReadAsync(dir, CancellationToken.None);
        var issues = validator.Validate(dataset, ValidationMode.Validate);

        if (issues.Count == 0)
        {
            Console.WriteLine($"OK: {dataset.Places.Count} places, {dataset.Narrations.Count} narrations valid.");
            return 0;
        }

        foreach (var issue in issues)
        {
            Console.Error.WriteLine($"  {issue.Path}: {issue.Message}");
        }

        Console.Error.WriteLine($"FAIL: {issues.Count} issue(s) found.");
        return 1;
    }

    private static async Task<int> RunGeocodeAsync(string dir)
    {
        using var host = BuildHost();
        using var scope = host.Services.CreateScope();
        var handler = scope.ServiceProvider.GetRequiredService<GeocodeDatasetHandler>();

        try
        {
            var report = await handler.HandleAsync(dir, CancellationToken.None);
            foreach (var warning in report.Warnings)
            {
                Console.Error.WriteLine($"WARN: {warning}");
            }

            Console.WriteLine($"Geocode complete: filled {report.Filled}, skipped {report.Skipped}, failed {report.Failed}.");
            return 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"File error: {ex.Message}");
            return 1;
        }
    }

    private static async Task<int> RunImportAsync(string dir)
    {
        using var host = BuildHost();
        using var scope = host.Services.CreateScope();
        var handler = scope.ServiceProvider.GetService<ImportKbDatasetHandler>();
        if (handler is null)
        {
            Console.Error.WriteLine("Missing ConnectionStrings:Default. Configure user-secrets or environment variable.");
            return 3;
        }

        try
        {
            var result = await handler.HandleAsync(dir, CancellationToken.None);
            if (!result.IsSuccess)
            {
                foreach (var issue in handler.LastIssues)
                {
                    Console.Error.WriteLine($"  {issue.Path}: {issue.Message}");
                }

                Console.Error.WriteLine($"FAIL: {result.Error.Message}");
                return 1;
            }

            var r = result.Value;
            Console.WriteLine(
                $"Places: created {r.Created}, updated {r.Updated}, deactivated {r.Deactivated}, unchanged {r.Unchanged}");
            Console.WriteLine(
                $"Narrations: created {r.NarrationsCreated}, updated {r.NarrationsUpdated}, deactivated {r.NarrationsDeactivated}, unchanged {r.NarrationsUnchanged}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Database error: {ex.Message}");
            Console.Error.WriteLine("Hint: make sure you ran `dotnet tool run dotnet-ef database update --context KbDbContext`.");
            return 3;
        }
    }

    private static async Task<int> RunStatsAsync()
    {
        using var host = BuildHost();
        using var scope = host.Services.CreateScope();
        var query = scope.ServiceProvider.GetService<KbStatsQuery>();
        if (query is null)
        {
            Console.Error.WriteLine("Missing ConnectionStrings:Default.");
            return 3;
        }

        var stats = await query.HandleAsync(CancellationToken.None);
        var verifiedPct = stats.ActivePlaces == 0 ? 0.0 : (double)stats.VerifiedPlaces / stats.ActivePlaces * 100.0;
        Console.WriteLine($"Active places: {stats.ActivePlaces} (verified: {stats.VerifiedPlaces}, {verifiedPct:0}%)");
        Console.WriteLine($"Active narrations: {stats.ActiveNarrations}");
        Console.WriteLine($"Missing openingHours: {stats.MissingOpeningHours} | Missing price: {stats.MissingPrice}");
        Console.WriteLine();
        Console.WriteLine("By category:");
        foreach (var kv in stats.ByCategory)
        {
            Console.WriteLine($"  - {kv.Key}: {kv.Value}");
        }

        Console.WriteLine();
        Console.WriteLine("By area:");
        foreach (var kv in stats.ByArea)
        {
            Console.WriteLine($"  - {kv.Key}: {kv.Value}");
        }

        Console.WriteLine();
        Console.WriteLine("Coverage checks:");
        foreach (var check in stats.Checks)
        {
            var badge = check.Passed ? "PASS" : "FAIL";
            Console.WriteLine($"  [{badge}] {check.Name}: {check.Actual} (required {check.Required})");
        }

        return stats.MeetsAllThresholds ? 0 : 2;
    }

    private static async Task<int> RunIndexAsync()
    {
        IHost host;
        try
        {
            host = BuildHost();
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Configuration error: {ex.Message}");
            return 1;
        }

        using (host)
        using (var scope = host.Services.CreateScope())
        {
            var handler = scope.ServiceProvider.GetService<IndexKnowledgeHandler>();
            if (handler is null)
            {
                Console.Error.WriteLine("Missing ConnectionStrings:Default.");
                return 3;
            }

            try
            {
                var result = await handler.HandleAsync(CancellationToken.None);
                if (!result.IsSuccess)
                {
                    Console.Error.WriteLine($"FAIL: {result.Error.Message}");
                    return 3;
                }

                var r = result.Value;
                Console.WriteLine($"embedded {r.Embedded}, unchanged {r.Unchanged}, deleted {r.Deleted}, model {r.Model}");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine($"Index error: {ex.Message}");
                return 3;
            }
        }
    }

    private static IHost BuildHost()
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddUserSecrets(typeof(Program).Assembly, optional: true);
        builder.Configuration.AddEnvironmentVariables();
        builder.Services.AddKBModule(builder.Configuration);
        return builder.Build();
    }

    private static void PrintUsage()
    {
        Console.WriteLine("Usage:");
        Console.WriteLine("  KbCli validate <dir>   Validate places.json, narrations.json and markdown files");
        Console.WriteLine("  KbCli geocode <dir>    Fill missing coordinates using MapService");
        Console.WriteLine("  KbCli import <dir>     Validate and upsert dataset into PostgreSQL kb schema");
        Console.WriteLine("  KbCli stats            Print KB coverage report from PostgreSQL");
        Console.WriteLine("  KbCli index            Embed active KB places & narrations into pgvector");
    }
}
