using System;
using System.Threading;
using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using UserService.Domain.Interfaces;
using UserService.Infrastructure.Data;
using UserService.Infrastructure.Repositories;

namespace UserService.Infrastructure;

public static class Startup
{
    public static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") 
            ?? "Host=localhost;Port=5432;Database=userservice;Username=postgres;Password=postgres";

        services.AddDbContext<UserDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IUserRepository, UserRepository>();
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
                    var db = scope.ServiceProvider.GetRequiredService<UserDbContext>();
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

