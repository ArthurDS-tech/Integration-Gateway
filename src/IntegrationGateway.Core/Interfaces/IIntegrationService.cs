using IntegrationGateway.Core.Models;

namespace IntegrationGateway.Core.Interfaces;

public interface IIntegrationService
{
    Task<IntegrationResponse> ExecuteAsync(IntegrationRequest request, CancellationToken cancellationToken = default);
    Task<bool> IsHealthyAsync(string provider, CancellationToken cancellationToken = default);
    Task<IEnumerable<string>> GetAvailableProvidersAsync();
}

public interface IProviderAdapter
{
    string ProviderName { get; }
    Task<IntegrationResponse> ExecuteAsync(IntegrationRequest request, CancellationToken cancellationToken = default);
    Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default);
}

public interface IAuthenticationProvider
{
    Task<string> GetTokenAsync(AuthenticationConfig config, CancellationToken cancellationToken = default);
    Task<Dictionary<string, string>> GetAuthHeadersAsync(AuthenticationConfig config, CancellationToken cancellationToken = default);
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiry = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPatternAsync(string pattern, CancellationToken cancellationToken = default);
}

public interface IRateLimitService
{
    Task<bool> IsAllowedAsync(string clientId, string endpoint, CancellationToken cancellationToken = default);
    Task<RateLimitInfo> GetLimitInfoAsync(string clientId, string endpoint, CancellationToken cancellationToken = default);
}

public interface IPayloadTransformer
{
    Task<string> TransformAsync(object payload, ContentType from, ContentType to, CancellationToken cancellationToken = default);
    Task<T?> DeserializeAsync<T>(string content, ContentType contentType, CancellationToken cancellationToken = default);
}

public class RateLimitInfo
{
    public int Remaining { get; set; }
    public int Limit { get; set; }
    public DateTime ResetTime { get; set; }
}