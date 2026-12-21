using Microsoft.Extensions.DependencyInjection;

namespace Trips.Application;

public static class TripsApplicationModule
{
    public static IServiceCollection AddTripsApplication(this IServiceCollection services)
    {
        return services;
    }
}
