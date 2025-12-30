using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Services;
using IntegrationGateway.Infrastructure.Services;
using IntegrationGateway.Infrastructure.Authentication;
using IntegrationGateway.Infrastructure.Adapters;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using StackExchange.Redis;
using System.Threading.RateLimiting;

namespace IntegrationGateway.Api.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddIntegrationServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Redis
        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            var connectionString = configuration.GetConnectionString("Redis") ?? "localhost:6379";
            return ConnectionMultiplexer.Connect(connectionString);
        });

        // Core services
        services.AddScoped<IIntegrationService, IntegrationService>();
        services.AddScoped<ICacheService, RedisCacheService>();
        services.AddScoped<IRateLimitService, RateLimitService>();
        services.AddScoped<IPayloadTransformer, PayloadTransformer>();
        services.AddScoped<IAuthenticationProvider, OAuth2AuthenticationProvider>();

        // HTTP clients
        services.AddHttpClient();

        // Provider adapters would be registered here
        // services.AddScoped<IProviderAdapter, PaymentProviderAdapter>();
        // services.AddScoped<IProviderAdapter, AntiFraudProviderAdapter>();

        return services;
    }

    public static IServiceCollection AddAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.Authority = configuration["Authentication:Authority"];
                options.Audience = configuration["Authentication:Audience"];
                options.RequireHttpsMetadata = !Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT")?.Equals("Development", StringComparison.OrdinalIgnoreCase) ?? true;
            });

        return services;
    }

    public static IServiceCollection AddRateLimiting(this IServiceCollection services)
    {
        services.AddRateLimiter(options =>
        {
            options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(context =>
            {
                var clientId = context.User?.FindFirst("client_id")?.Value ?? context.Connection.RemoteIpAddress?.ToString() ?? "anonymous";
                
                return RateLimitPartition.GetFixedWindowLimiter(clientId, _ =>
                    new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 100,
                        Window = TimeSpan.FromMinutes(1),
                        QueueProcessingOrder = QueueProcessingOrder.OldestFirst,
                        QueueLimit = 10
                    });
            });

            options.OnRejected = async (context, token) =>
            {
                context.HttpContext.Response.StatusCode = 429;
                await context.HttpContext.Response.WriteAsync("Rate limit exceeded", token);
            };
        });

        return services;
    }

    public static IServiceCollection AddHealthChecks(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddHealthChecks()
            .AddRedis(configuration.GetConnectionString("Redis") ?? "localhost:6379")
            .AddNpgSql(configuration.GetConnectionString("DefaultConnection") ?? "");

        return services;
    }
}