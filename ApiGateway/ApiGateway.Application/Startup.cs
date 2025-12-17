using Microsoft.Extensions.DependencyInjection;
using ApiGateway.Application.Services;

namespace ApiGateway.Application;

public static class Startup
{
    public static void ConfigureServices(IServiceCollection services)
    {
        services.AddScoped<ProfileAggregationService>();
    }
}

