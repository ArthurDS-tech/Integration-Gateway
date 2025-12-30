using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace IntegrationGateway.Infrastructure.Services;

public class RateLimitService : IRateLimitService
{
    private readonly IDatabase _database;
    private readonly ILogger<RateLimitService> _logger;

    public RateLimitService(IConnectionMultiplexer redis, ILogger<RateLimitService> logger)
    {
        _database = redis.GetDatabase();
        _logger = logger;
    }

    public async Task<bool> IsAllowedAsync(string clientId, string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTime.UtcNow;
            var minuteKey = $"rate_limit:{clientId}:{endpoint}:minute:{now:yyyyMMddHHmm}";
            var hourKey = $"rate_limit:{clientId}:{endpoint}:hour:{now:yyyyMMddHH}";
            var dayKey = $"rate_limit:{clientId}:{endpoint}:day:{now:yyyyMMdd}";

            var batch = _database.CreateBatch();
            
            var minuteTask = batch.StringIncrementAsync(minuteKey);
            var hourTask = batch.StringIncrementAsync(hourKey);
            var dayTask = batch.StringIncrementAsync(dayKey);
            
            batch.Execute();

            var minuteCount = await minuteTask;
            var hourCount = await hourTask;
            var dayCount = await dayTask;

            // Set expiry for keys
            if (minuteCount == 1)
                await _database.KeyExpireAsync(minuteKey, TimeSpan.FromMinutes(1));
            if (hourCount == 1)
                await _database.KeyExpireAsync(hourKey, TimeSpan.FromHours(1));
            if (dayCount == 1)
                await _database.KeyExpireAsync(dayKey, TimeSpan.FromDays(1));

            // Default limits - should come from configuration
            const int minuteLimit = 100;
            const int hourLimit = 1000;
            const int dayLimit = 10000;

            var allowed = minuteCount <= minuteLimit && hourCount <= hourLimit && dayCount <= dayLimit;
            
            if (!allowed)
            {
                _logger.LogWarning("Rate limit exceeded for client {ClientId} on endpoint {Endpoint}. " +
                    "Minute: {MinuteCount}/{MinuteLimit}, Hour: {HourCount}/{HourLimit}, Day: {DayCount}/{DayLimit}",
                    clientId, endpoint, minuteCount, minuteLimit, hourCount, hourLimit, dayCount, dayLimit);
            }

            return allowed;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error checking rate limit for client {ClientId} on endpoint {Endpoint}", clientId, endpoint);
            return true; // Allow on error to avoid blocking legitimate requests
        }
    }

    public async Task<RateLimitInfo> GetLimitInfoAsync(string clientId, string endpoint, CancellationToken cancellationToken = default)
    {
        try
        {
            var now = DateTime.UtcNow;
            var minuteKey = $"rate_limit:{clientId}:{endpoint}:minute:{now:yyyyMMddHHmm}";
            
            var currentCount = await _database.StringGetAsync(minuteKey);
            var count = currentCount.HasValue ? (int)currentCount : 0;
            
            return new RateLimitInfo
            {
                Remaining = Math.Max(0, 100 - count), // Default limit of 100 per minute
                Limit = 100,
                ResetTime = now.AddMinutes(1).Date.AddHours(now.Hour).AddMinutes(now.Minute + 1)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting rate limit info for client {ClientId} on endpoint {Endpoint}", clientId, endpoint);
            return new RateLimitInfo { Remaining = 100, Limit = 100, ResetTime = DateTime.UtcNow.AddMinutes(1) };
        }
    }
}