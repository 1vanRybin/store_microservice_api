using System;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Domain.Interfaces;
using OrderService.Infrastructure.Data;
using OrderService.Infrastructure.Messaging;
using OrderService.Infrastructure.Repositories;

namespace OrderService.Infrastructure;

public static class Startup
{
    public static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Host=localhost;Port=5433;Database=orderservice;Username=postgres;Password=postgres";

        services.AddDbContext<OrderDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IOrderRepository, OrderRepository>();

        MassTransitConfiguration.ConfigureMassTransit(services, configuration);
    }

    public static void Configure(IApplicationBuilder app)
    {
        var retries = 10;
        var delay = TimeSpan.FromSeconds(3);
        
        for (int i = 0; i < retries; i++)
        {
            try
            {
                using (var scope = app.ApplicationServices.CreateScope())
                {
                    var db = scope.ServiceProvider.GetRequiredService<OrderDbContext>();
                    db.Database.EnsureCreated();
                    return;
                }
            }
            catch (Exception ex) when (i < retries - 1)
            {
                Console.WriteLine($"Failed to connect to database (attempt {i + 1}/{retries}): {ex.Message}");
                Thread.Sleep(delay);
            }
        }
    }
}

