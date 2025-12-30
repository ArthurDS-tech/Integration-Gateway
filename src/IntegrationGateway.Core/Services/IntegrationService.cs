using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.Extensions.Logging;
using System.Diagnostics;

namespace IntegrationGateway.Core.Services;

public class IntegrationService : IIntegrationService
{
    private readonly IEnumerable<IProviderAdapter> _providers;
    private readonly ICacheService _cacheService;
    private readonly IRateLimitService _rateLimitService;
    private readonly ILogger<IntegrationService> _logger;

    public IntegrationService(
        IEnumerable<IProviderAdapter> providers,
        ICacheService cacheService,
        IRateLimitService rateLimitService,
        ILogger<IntegrationService> logger)
    {
        _providers = providers;
        _cacheService = cacheService;
        _rateLimitService = rateLimitService;
        _logger = logger;
    }

    public async Task<IntegrationResponse> ExecuteAsync(IntegrationRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            _logger.LogInformation("Executing integration request {RequestId} for provider {Provider}", 
                request.RequestId, request.Provider);

            // Rate limiting check
            var isAllowed = await _rateLimitService.IsAllowedAsync(request.ClientId, request.Endpoint, cancellationToken);
            if (!isAllowed)
            {
                _logger.LogWarning("Rate limit exceeded for client {ClientId} on endpoint {Endpoint}", 
                    request.ClientId, request.Endpoint);
                
                return new IntegrationResponse
                {
                    RequestId = request.RequestId,
                    IsSuccess = false,
                    StatusCode = 429,
                    ErrorMessage = "Rate limit exceeded",
                    Duration = stopwatch.Elapsed
                };
            }

            // Check cache first
            var cacheKey = GenerateCacheKey(request);
            var cachedResponse = await _cacheService.GetAsync<IntegrationResponse>(cacheKey, cancellationToken);
            if (cachedResponse != null)
            {
                _logger.LogInformation("Cache hit for request {RequestId}", request.RequestId);
                cachedResponse.FromCache = true;
                cachedResponse.Duration = stopwatch.Elapsed;
                return cachedResponse;
            }

            // Find provider
            var provider = _providers.FirstOrDefault(p => p.ProviderName.Equals(request.Provider, StringComparison.OrdinalIgnoreCase));
            if (provider == null)
            {
                _logger.LogError("Provider {Provider} not found", request.Provider);
                return new IntegrationResponse
                {
                    RequestId = request.RequestId,
                    IsSuccess = false,
                    StatusCode = 404,
                    ErrorMessage = $"Provider '{request.Provider}' not found",
                    Duration = stopwatch.Elapsed
                };
            }

            // Execute request
            var response = await provider.ExecuteAsync(request, cancellationToken);
            response.Duration = stopwatch.Elapsed;

            // Cache successful responses
            if (response.IsSuccess && response.StatusCode == 200)
            {
                await _cacheService.SetAsync(cacheKey, response, TimeSpan.FromMinutes(5), cancellationToken);
            }

            _logger.LogInformation("Integration request {RequestId} completed in {Duration}ms with status {StatusCode}", 
                request.RequestId, stopwatch.ElapsedMilliseconds, response.StatusCode);

            return response;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing integration request {RequestId}", request.RequestId);
            
            return new IntegrationResponse
            {
                RequestId = request.RequestId,
                IsSuccess = false,
                StatusCode = 500,
                ErrorMessage = "Internal server error",
                Duration = stopwatch.Elapsed
            };
        }
    }

    public async Task<bool> IsHealthyAsync(string provider, CancellationToken cancellationToken = default)
    {
        var providerAdapter = _providers.FirstOrDefault(p => p.ProviderName.Equals(provider, StringComparison.OrdinalIgnoreCase));
        if (providerAdapter == null)
            return false;

        try
        {
            return await providerAdapter.IsHealthyAsync(cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Health check failed for provider {Provider}", provider);
            return false;
        }
    }

    public async Task<IEnumerable<string>> GetAvailableProvidersAsync()
    {
        return await Task.FromResult(_providers.Select(p => p.ProviderName));
    }

    private static string GenerateCacheKey(IntegrationRequest request)
    {
        var keyParts = new[]
        {
            request.Provider,
            request.Endpoint,
            request.Method,
            request.Payload?.GetHashCode().ToString() ?? "null"
        };
        
        return string.Join(":", keyParts);
    }
}