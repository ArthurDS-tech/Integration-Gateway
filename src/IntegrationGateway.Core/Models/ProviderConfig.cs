namespace IntegrationGateway.Core.Models;

public class ProviderConfig
{
    public string Name { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = string.Empty;
    public string SandboxUrl { get; set; } = string.Empty;
    public AuthenticationConfig Authentication { get; set; } = new();
    public Dictionary<string, EndpointConfig> Endpoints { get; set; } = new();
    public RetryConfig Retry { get; set; } = new();
    public CircuitBreakerConfig CircuitBreaker { get; set; } = new();
    public CacheConfig Cache { get; set; } = new();
    public RateLimitConfig RateLimit { get; set; } = new();
    public bool IsActive { get; set; } = true;
}

public class AuthenticationConfig
{
    public AuthenticationType Type { get; set; }
    public string? ApiKey { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? TokenEndpoint { get; set; }
    public string? Scope { get; set; }
    public Dictionary<string, string> Headers { get; set; } = new();
}

public class EndpointConfig
{
    public string Path { get; set; } = string.Empty;
    public string Method { get; set; } = "GET";
    public ContentType RequestFormat { get; set; } = ContentType.Json;
    public ContentType ResponseFormat { get; set; } = ContentType.Json;
    public bool RequiresAuth { get; set; } = true;
    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(30);
    public bool Cacheable { get; set; } = false;
    public TimeSpan CacheDuration { get; set; } = TimeSpan.FromMinutes(5);
}

public class RetryConfig
{
    public int MaxAttempts { get; set; } = 3;
    public TimeSpan InitialDelay { get; set; } = TimeSpan.FromSeconds(1);
    public TimeSpan MaxDelay { get; set; } = TimeSpan.FromSeconds(30);
    public double BackoffMultiplier { get; set; } = 2.0;
}

public class CircuitBreakerConfig
{
    public int FailureThreshold { get; set; } = 5;
    public TimeSpan OpenTimeout { get; set; } = TimeSpan.FromMinutes(1);
    public int SamplingDuration { get; set; } = 60;
}

public class CacheConfig
{
    public bool Enabled { get; set; } = true;
    public TimeSpan DefaultTtl { get; set; } = TimeSpan.FromMinutes(5);
    public string KeyPrefix { get; set; } = string.Empty;
}

public class RateLimitConfig
{
    public int RequestsPerMinute { get; set; } = 100;
    public int RequestsPerHour { get; set; } = 1000;
    public int RequestsPerDay { get; set; } = 10000;
}

public enum AuthenticationType
{
    None,
    ApiKey,
    OAuth2,
    Bearer
}

public enum ContentType
{
    Json,
    Xml,
    FormUrlEncoded
}