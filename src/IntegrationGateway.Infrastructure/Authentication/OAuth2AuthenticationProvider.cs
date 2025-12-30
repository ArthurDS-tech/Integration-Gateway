using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.Extensions.Logging;
using System.Text;
using System.Text.Json;

namespace IntegrationGateway.Infrastructure.Authentication;

public class OAuth2AuthenticationProvider : IAuthenticationProvider
{
    private readonly HttpClient _httpClient;
    private readonly ICacheService _cacheService;
    private readonly ILogger<OAuth2AuthenticationProvider> _logger;
    private readonly Dictionary<string, TokenInfo> _tokenCache = new();

    public OAuth2AuthenticationProvider(
        HttpClient httpClient,
        ICacheService cacheService,
        ILogger<OAuth2AuthenticationProvider> logger)
    {
        _httpClient = httpClient;
        _cacheService = cacheService;
        _logger = logger;
    }

    public async Task<string> GetTokenAsync(AuthenticationConfig config, CancellationToken cancellationToken = default)
    {
        var cacheKey = $"oauth_token:{config.ClientId}";
        
        // Try cache first
        var cachedToken = await _cacheService.GetAsync<TokenInfo>(cacheKey, cancellationToken);
        if (cachedToken != null && cachedToken.ExpiresAt > DateTime.UtcNow.AddMinutes(5))
        {
            return cachedToken.AccessToken;
        }

        // Get new token
        var tokenInfo = await RequestTokenAsync(config, cancellationToken);
        
        // Cache token
        await _cacheService.SetAsync(cacheKey, tokenInfo, 
            TimeSpan.FromSeconds(tokenInfo.ExpiresIn - 300), cancellationToken); // Cache for expires_in - 5 minutes
        
        return tokenInfo.AccessToken;
    }

    public async Task<Dictionary<string, string>> GetAuthHeadersAsync(AuthenticationConfig config, CancellationToken cancellationToken = default)
    {
        var headers = new Dictionary<string, string>();

        switch (config.Type)
        {
            case AuthenticationType.OAuth2:
                var token = await GetTokenAsync(config, cancellationToken);
                headers["Authorization"] = $"Bearer {token}";
                break;
                
            case AuthenticationType.Bearer:
                if (!string.IsNullOrEmpty(config.ApiKey))
                    headers["Authorization"] = $"Bearer {config.ApiKey}";
                break;
                
            case AuthenticationType.ApiKey:
                if (!string.IsNullOrEmpty(config.ApiKey))
                    headers["X-API-Key"] = config.ApiKey;
                break;
        }

        // Add custom headers
        foreach (var header in config.Headers)
        {
            headers[header.Key] = header.Value;
        }

        return headers;
    }

    private async Task<TokenInfo> RequestTokenAsync(AuthenticationConfig config, CancellationToken cancellationToken)
    {
        try
        {
            _logger.LogInformation("Requesting OAuth2 token for client {ClientId}", config.ClientId);

            var requestBody = new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = config.ClientId ?? string.Empty,
                ["client_secret"] = config.ClientSecret ?? string.Empty
            };

            if (!string.IsNullOrEmpty(config.Scope))
                requestBody["scope"] = config.Scope;

            var content = new FormUrlEncodedContent(requestBody);
            var response = await _httpClient.PostAsync(config.TokenEndpoint, content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _logger.LogError("Failed to get OAuth2 token. Status: {StatusCode}, Content: {Content}", 
                    response.StatusCode, errorContent);
                throw new InvalidOperationException($"Failed to get OAuth2 token: {response.StatusCode}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var tokenResponse = JsonSerializer.Deserialize<TokenResponse>(responseContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
            });

            if (tokenResponse == null || string.IsNullOrEmpty(tokenResponse.AccessToken))
                throw new InvalidOperationException("Invalid token response");

            return new TokenInfo
            {
                AccessToken = tokenResponse.AccessToken,
                TokenType = tokenResponse.TokenType ?? "Bearer",
                ExpiresIn = tokenResponse.ExpiresIn,
                ExpiresAt = DateTime.UtcNow.AddSeconds(tokenResponse.ExpiresIn)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error requesting OAuth2 token for client {ClientId}", config.ClientId);
            throw;
        }
    }

    private class TokenResponse
    {
        public string AccessToken { get; set; } = string.Empty;
        public string? TokenType { get; set; }
        public int ExpiresIn { get; set; }
        public string? Scope { get; set; }
    }

    private class TokenInfo
    {
        public string AccessToken { get; set; } = string.Empty;
        public string TokenType { get; set; } = "Bearer";
        public int ExpiresIn { get; set; }
        public DateTime ExpiresAt { get; set; }
    }
}