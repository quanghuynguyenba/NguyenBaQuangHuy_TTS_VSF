using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace Shared.AgentClient;

public static class AgentClientServiceCollectionExtensions
{
    public const string HealthHttpClientName = "agent";

    public static IServiceCollection AddAgentClient(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services
            .AddOptions<AgentClientOptions>()
            .Bind(configuration.GetSection(AgentClientOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddHttpClient(HealthHttpClientName, (serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AgentClientOptions>>().Value;
            client.BaseAddress = options.BaseUrl;
            client.Timeout = TimeSpan.FromSeconds(options.HealthTimeoutSeconds);
        });

        services.AddHttpClient(AgentClient.HttpClientName, (serviceProvider, client) =>
        {
            var options = serviceProvider.GetRequiredService<IOptions<AgentClientOptions>>().Value;
            client.BaseAddress = options.BaseUrl;
            client.Timeout = Timeout.InfiniteTimeSpan;
        });

        services.AddSingleton<IAgentClient, AgentClient>();

        return services;
    }
}
