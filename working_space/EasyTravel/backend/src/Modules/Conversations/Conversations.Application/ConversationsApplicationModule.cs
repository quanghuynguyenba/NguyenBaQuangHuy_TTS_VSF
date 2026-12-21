using Microsoft.Extensions.DependencyInjection;

namespace Conversations.Application;

public static class ConversationsApplicationModule
{
    public static IServiceCollection AddConversationsApplication(this IServiceCollection services)
    {
        return services;
    }
}
