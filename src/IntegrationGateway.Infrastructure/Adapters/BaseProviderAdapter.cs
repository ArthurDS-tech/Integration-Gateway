using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.Extensions.Logging;
using Polly;
using Polly.CircuitBreaker;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json;

namespace IntegrationGateway.Infrastructure.Adapters;

public abstract class BaseProviderAdapter : IProviderAdapter
{
    protected readonly HttpClient HttpClient;
    protected readonly IAuthenticationProvider AuthProvider;
    protected readonly IPayloadTransformer PayloadTransformer;
    protected readonly ILogger Logger;
    protected readonly ProviderConfig Config;
    protected readonly ResiliencePipeline ResiliencePipeline;

    public abstract string ProviderName { get; }

    protected BaseProviderAdapter(
        HttpClient httpClient,
        IAuthenticationProvider authProvider,
        IPayloadTransformer payloadTransformer,
        ILogger logger,
        ProviderConfig config)
    {
        HttpClient = httpClient;
        AuthProvider = authProvider;
        PayloadTransformer = payloadTransformer;
        Logger = logger;
        Config = config;
        
        ResiliencePipeline = CreateResiliencePipeline();
    }

    public virtual async Task<IntegrationResponse> ExecuteAsync(IntegrationRequest request, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();
        
        try
        {
            Logger.LogInformation("Executing request {RequestId} to {Provider} endpoint {Endpoint}", 
                request.RequestId, ProviderName, request.Endpoint);

            var response = await ResiliencePipeline.ExecuteAsync(async (ct) =>
            {
                return await ExecuteRequestAsync(request, ct);
            }, cancellationToken);

            response.Duration = stopwatch.Elapsed;
            return response;
        }
        catch (BrokenCircuitException ex)
        {
            Logger.LogError(ex, "Circuit breaker is open for provider {Provider}", ProviderName);
            return new IntegrationResponse
            {
                RequestId = request.RequestId,
                IsSuccess = false,
                StatusCode = 503,
                ErrorMessage = "Service temporarily unavailable",
                Duration = stopwatch.Elapsed
            };
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Error executing request {RequestId} to provider {Provider}", 
                request.RequestId, ProviderName);
            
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

    public virtual async Task<bool> IsHealthyAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var healthEndpoint = GetHealthCheckEndpoint();
            if (string.IsNullOrEmpty(healthEndpoint))
                return true; // No health check endpoint configured

            var response = await HttpClient.GetAsync(healthEndpoint, cancellationToken);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Health check failed for provider {Provider}", ProviderName);
            return false;
        }
    }

    protected virtual async Task<IntegrationResponse> ExecuteRequestAsync(IntegrationRequest request, CancellationToken cancellationToken)
    {
        var endpointConfig = GetEndpointConfig(request.Endpoint);
        var baseUrl = request.UseSandbox && !string.IsNullOrEmpty(Config.SandboxUrl) 
            ? Config.SandboxUrl 
            : Config.BaseUrl;
        
        var url = $"{baseUrl.TrimEnd('/')}/{endpointConfig.Path.TrimStart('/')}";
        
        using var httpRequest = new HttpRequestMessage(new HttpMethod(request.Method), url);
        
        // Add authentication headers
        if (endpointConfig.RequiresAuth)
        {
            var authHeaders = await AuthProvider.GetAuthHeadersAsync(Config.Authentication, cancellationToken);
            foreach (var header in authHeaders)
            {
                httpRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
            }
        }

        // Add custom headers
        foreach (var header in request.Headers)
        {
            httpRequest.Headers.TryAddWithoutValidation(header.Key, header.Value);
        }

        // Add payload
        if (request.Payload != null && request.Method != "GET")
        {
            var content = await PayloadTransformer.TransformAsync(
                request.Payload, 
                ContentType.Json, 
                endpointConfig.RequestFormat, 
                cancellationToken);
            
            httpRequest.Content = new StringContent(content, Encoding.UTF8, GetContentType(endpointConfig.RequestFormat));
        }

        // Set timeout
        using var timeoutCts = new CancellationTokenSource(endpointConfig.Timeout);
        using var combinedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, timeoutCts.Token);

        var httpResponse = await HttpClient.SendAsync(httpRequest, combinedCts.Token);
        
        var responseContent = await httpResponse.Content.ReadAsStringAsync(combinedCts.Token);
        
        return new IntegrationResponse
        {
            RequestId = request.RequestId,
            IsSuccess = httpResponse.IsSuccessStatusCode,
            StatusCode = (int)httpResponse.StatusCode,
            Data = await DeserializeResponse(responseContent, endpointConfig.ResponseFormat),
            Headers = httpResponse.Headers.ToDictionary(h => h.Key, h => string.Join(",", h.Value)),
            Timestamp = DateTime.UtcNow
        };
    }

    protected virtual EndpointConfig GetEndpointConfig(string endpoint)
    {
        if (Config.Endpoints.TryGetValue(endpoint, out var config))
            return config;

        // Return default config if endpoint not found
        return new EndpointConfig
        {
            Path = endpoint,
            Method = "GET",
            RequestFormat = ContentType.Json,
            ResponseFormat = ContentType.Json,
            RequiresAuth = true,
            Timeout = TimeSpan.FromSeconds(30)
        };
    }

    protected virtual string GetHealthCheckEndpoint()
    {
        return Config.Endpoints.ContainsKey("health") ? Config.Endpoints["health"].Path : string.Empty;
    }

    protected virtual async Task<object?> DeserializeResponse(string content, ContentType contentType)
    {
        if (string.IsNullOrEmpty(content))
            return null;

        try
        {
            return contentType switch
            {
                ContentType.Json => JsonSerializer.Deserialize<object>(content),
                ContentType.Xml => content, // Return as string for XML
                _ => content
            };
        }
        catch (Exception ex)
        {
            Logger.LogWarning(ex, "Failed to deserialize response content as {ContentType}", contentType);
            return content;
        }
    }

    protected virtual string GetContentType(ContentType contentType)
    {
        return contentType switch
        {
            ContentType.Json => "application/json",
            ContentType.Xml => "application/xml",
            ContentType.FormUrlEncoded => "application/x-www-form-urlencoded",
            _ => "application/json"
        };
    }

    private ResiliencePipeline CreateResiliencePipeline()
    {
        return new ResiliencePipelineBuilder()
            .AddRetry(new Polly.Retry.RetryStrategyOptions
            {
                MaxRetryAttempts = Config.Retry.MaxAttempts,
                Delay = Config.Retry.InitialDelay,
                MaxDelay = Config.Retry.MaxDelay,
                BackoffType = Polly.Retry.DelayBackoffType.Exponential,
                UseJitter = true,
                ShouldHandle = new PredicateBuilder().Handle<HttpRequestException>()
                    .Handle<TaskCanceledException>()
                    .HandleResult<IntegrationResponse>(r => !r.IsSuccess && IsRetryableStatusCode(r.StatusCode))
            })
            .AddCircuitBreaker(new CircuitBreakerStrategyOptions<IntegrationResponse>
            {
                FailureRatio = 0.5,
                SamplingDuration = TimeSpan.FromSeconds(Config.CircuitBreaker.SamplingDuration),
                MinimumThroughput = Config.CircuitBreaker.FailureThreshold,
                BreakDuration = Config.CircuitBreaker.OpenTimeout,
                ShouldHandle = new PredicateBuilder<IntegrationResponse>()
                    .HandleResult(r => !r.IsSuccess && r.StatusCode >= 500)
            })
            .Build();
    }

    private static bool IsRetryableStatusCode(int statusCode)
    {
        return statusCode >= 500 || statusCode == 429 || statusCode == 408;
    }
}