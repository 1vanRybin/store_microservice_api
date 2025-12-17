using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Ocelot.DependencyInjection;
using Ocelot.Provider.Polly;
using OpenTelemetry.Metrics;
using System.Text;
using ApiGateway.Application;
using Microsoft.Extensions.Caching.Distributed;
using Polly;
using Polly.Extensions.Http;
using System.Net;
using HotChocolate.AspNetCore;
using ApiGateway.API.GraphQL;
using Grpc.Net.Client;
using Microsoft.AspNetCore.RateLimiting;
using Ocelot.Middleware;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Logging;

namespace ApiGateway.API;

public static class Startup
{
    public static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers();
        services.AddEndpointsApiExplorer();
        services.AddSwaggerGen(c =>
        {
            c.SwaggerDoc("v1", new OpenApiInfo 
            { 
                Title = "Store Microservice API Gateway", 
                Version = "v1",
                Description = "API Gateway for Store Microservice Architecture"
            });
            
            // Добавляем JWT авторизацию в Swagger
            c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
            {
                Description = "JWT Authorization header using the Bearer scheme. Enter 'Bearer' [space] and then your token in the text input below. Example: \"Bearer 12345abcdef\"",
                Name = "Authorization",
                In = ParameterLocation.Header,
                Type = SecuritySchemeType.ApiKey,
                Scheme = "Bearer",
                BearerFormat = "JWT"
            });
            
            c.AddSecurityRequirement(new OpenApiSecurityRequirement
            {
                {
                    new OpenApiSecurityScheme
                    {
                        Reference = new OpenApiReference
                        {
                            Type = ReferenceType.SecurityScheme,
                            Id = "Bearer"
                        }
                    },
                    Array.Empty<string>()
                }
            });
        });
        services.AddHealthChecks();

        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = System.Threading.RateLimiting.PartitionedRateLimiter.Create<HttpContext, string>(context =>
                System.Threading.RateLimiting.RateLimitPartition.GetFixedWindowLimiter(
                    partitionKey: context.User.Identity?.Name ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous",
                    factory: partition => new System.Threading.RateLimiting.FixedWindowRateLimiterOptions
                    {
                        AutoReplenishment = true,
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1)
                    }));
            options.RejectionStatusCode = 429;
        });

        services.AddOpenTelemetry()
            .WithMetrics(metrics =>
            {
                metrics.AddAspNetCoreInstrumentation()
                       .AddHttpClientInstrumentation()
                       .AddPrometheusExporter();
            });

        var redisConnection = configuration.GetConnectionString("Redis") ?? "localhost:6379";
        services.AddStackExchangeRedisCache(options =>
        {
            options.Configuration = redisConnection;
        });

        var retryPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .OrResult(msg => msg.StatusCode == HttpStatusCode.ServiceUnavailable)
            .WaitAndRetryAsync(
                retryCount: 3,
                sleepDurationProvider: retryAttempt => TimeSpan.FromSeconds(Math.Pow(2, retryAttempt)));

        var circuitBreakerPolicy = HttpPolicyExtensions
            .HandleTransientHttpError()
            .CircuitBreakerAsync(
                handledEventsAllowedBeforeBreaking: 5,
                durationOfBreak: TimeSpan.FromSeconds(30));

        var fallbackPolicy = Policy<HttpResponseMessage>
            .Handle<Exception>()
            .OrResult(r => !r.IsSuccessStatusCode)
            .FallbackAsync(
                fallbackAction: (ct) =>
                {
                    return Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)
                    {
                        Content = new StringContent("{\"error\":\"Service temporarily unavailable\"}", System.Text.Encoding.UTF8, "application/json")
                    });
                });

        var combinedPolicy = Policy.WrapAsync(retryPolicy, circuitBreakerPolicy, fallbackPolicy);

        services.AddHttpClient("UserService", client =>
        {
            client.BaseAddress = new Uri(configuration["Services:UserService"] ?? "http://localhost:5001");
            client.Timeout = TimeSpan.FromSeconds(10);
        })
        .AddPolicyHandler(combinedPolicy);

        services.AddHttpClient("OrderService", client =>
        {
            client.BaseAddress = new Uri(configuration["Services:OrderService"] ?? "http://localhost:5002");
            client.Timeout = TimeSpan.FromSeconds(10);
        })
        .AddPolicyHandler(combinedPolicy);

        services.AddHttpClient("ProductService", client =>
        {
            client.BaseAddress = new Uri(configuration["Services:ProductService"] ?? "http://localhost:5003");
            client.Timeout = TimeSpan.FromSeconds(10);
        })
        .AddPolicyHandler(combinedPolicy);

        var jwtKey = configuration["Jwt:Key"] ?? "YourSuperSecretKeyThatIsAtLeast32CharactersLong!";
        var jwtIssuer = configuration["Jwt:Issuer"] ?? "ApiGateway";
        var jwtAudience = configuration["Jwt:Audience"] ?? "ApiGateway";

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = jwtIssuer,
                    ValidAudience = jwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
                    ClockSkew = TimeSpan.Zero // Убираем запас времени для истечения токена
                };
                
                // Включаем подробное логирование для отладки
                options.Events = new Microsoft.AspNetCore.Authentication.JwtBearer.JwtBearerEvents
                {
                    OnMessageReceived = context =>
                    {
                        var loggerFactory = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
                        var logger = loggerFactory.CreateLogger("JwtBearer");
                        var authHeader = context.Request.Headers["Authorization"].ToString();
                        logger.LogInformation("JWT MessageReceived - Authorization header: {Header}, Path: {Path}", 
                            string.IsNullOrEmpty(authHeader) ? "NOT FOUND" : authHeader.Substring(0, Math.Min(50, authHeader.Length)), 
                            context.Request.Path);
                        return Task.CompletedTask;
                    },
                    OnAuthenticationFailed = context =>
                    {
                        var loggerFactory = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
                        var logger = loggerFactory.CreateLogger("JwtBearer");
                        logger.LogError(context.Exception, "JWT Authentication failed: {Error}, Path: {Path}", 
                            context.Exception?.Message, context.Request.Path);
                        return Task.CompletedTask;
                    },
                    OnTokenValidated = context =>
                    {
                        var loggerFactory = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
                        var logger = loggerFactory.CreateLogger("JwtBearer");
                        logger.LogInformation("JWT Token validated successfully for user: {User}", context.Principal?.Identity?.Name);
                        return Task.CompletedTask;
                    },
                    OnChallenge = context =>
                    {
                        var loggerFactory = context.HttpContext.RequestServices.GetRequiredService<ILoggerFactory>();
                        var logger = loggerFactory.CreateLogger("JwtBearer");
                        var authHeader = context.Request.Headers["Authorization"].ToString();
                        logger.LogWarning("JWT Challenge: Error={Error}, ErrorDescription={ErrorDescription}, Path={Path}, AuthHeader={AuthHeader}", 
                            context.Error, context.ErrorDescription, context.Request.Path,
                            string.IsNullOrEmpty(authHeader) ? "NOT FOUND" : authHeader.Substring(0, Math.Min(50, authHeader.Length)));
                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization();

        services.AddOcelot(configuration)
            .AddPolly();

        services
            .AddGraphQLServer()
            .AddQueryType<Query>()
            .ModifyRequestOptions(opt => opt.IncludeExceptionDetails = true);

        var userServiceGrpcUrl = configuration["Services:UserServiceGrpc"] ?? "http://userservice:80";
        var orderServiceGrpcUrl = configuration["Services:OrderServiceGrpc"] ?? "http://orderservice:80";
        var productServiceGrpcUrl = configuration["Services:ProductServiceGrpc"] ?? "http://productservice:80";

        services.AddSingleton(provider =>
        {
            var userChannel = GrpcChannel.ForAddress(userServiceGrpcUrl);
            return new ApiGateway.API.Protos.UserService.UserServiceClient(userChannel);
        });

        services.AddSingleton(provider =>
        {
            var orderChannel = GrpcChannel.ForAddress(orderServiceGrpcUrl);
            return new ApiGateway.API.Protos.OrderService.OrderServiceClient(orderChannel);
        });

        services.AddSingleton(provider =>
        {
            var productChannel = GrpcChannel.ForAddress(productServiceGrpcUrl);
            return new ApiGateway.API.Protos.ProductService.ProductServiceClient(productChannel);
        });

        // Для передачи HttpContext в сервисы
        services.AddHttpContextAccessor();

        Application.Startup.ConfigureServices(services);
    }

    public static void Configure(IApplicationBuilder app, IWebHostEnvironment env)
    {
        if (env.IsDevelopment())
        {
            app.UseSwagger();
            app.UseSwaggerUI();
        }

        app.UseRouting();

        app.UseRateLimiter();
        app.UseAuthentication();
        app.UseAuthorization();

        app.UseEndpoints(endpoints =>
        {
            endpoints.MapHealthChecks("/health");
            endpoints.MapPrometheusScrapingEndpoint();
            endpoints.MapControllers();
            endpoints.MapGraphQL("/graphql").RequireAuthorization();
        });
    }
}
