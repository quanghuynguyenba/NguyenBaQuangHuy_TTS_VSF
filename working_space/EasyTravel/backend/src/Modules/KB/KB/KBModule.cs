using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace KB;

public static class KBModule
{
    public static IServiceCollection AddKBModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        _ = configuration;
        return services;
    }

    public static IEndpointRouteBuilder MapKBEndpoints(this IEndpointRouteBuilder app)
    {
        _ = app.MapGroup("/api/kb").WithTags("KB");
        return app;
    }
}
