using Conversations.Application;
using Conversations.Application.Ports;
using Conversations.Infrastructure.Agent;
using Conversations.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Conversations.Infrastructure;

public static class ConversationsInfrastructureModule
{
    public static IServiceCollection AddConversationsInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException("Missing configuration 'ConnectionStrings:Default'");
        }

        services
            .AddOptions<ConversationOptions>()
            .BindConfiguration(ConversationOptions.SectionName)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(sp => sp.GetRequiredService<IOptions<ConversationOptions>>().Value);

        services.AddDbContext<ConversationsDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsql => npgsql.MigrationsHistoryTable(
                    ConversationsDbContext.MigrationsHistoryTableName,
                    ConversationsDbContext.SchemaName)));

        services.AddScoped<IConversationRepository, EfConversationRepository>();
        services.AddScoped<IAgentChatGateway, AgentChatGatewayAdapter>();

        return services;
    }

    public static async Task ApplyMigrationsAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ConversationsDbContext>();
        await dbContext.Database.MigrateAsync(ct);
    }
}
