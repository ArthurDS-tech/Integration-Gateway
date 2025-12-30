using IntegrationGateway.Core.Interfaces;
using IntegrationGateway.Core.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IntegrationGateway.Api.Controllers;

[ApiController]
[Route("api/v1/[controller]")]
[Authorize]
public class IntegrationController : ControllerBase
{
    private readonly IIntegrationService _integrationService;
    private readonly IRateLimitService _rateLimitService;
    private readonly ILogger<IntegrationController> _logger;

    public IntegrationController(
        IIntegrationService integrationService,
        IRateLimitService rateLimitService,
        ILogger<IntegrationController> logger)
    {
        _integrationService = integrationService;
        _rateLimitService = rateLimitService;
        _logger = logger;
    }

    [HttpPost("execute")]
    public async Task<ActionResult<IntegrationResponse>> ExecuteIntegration(
        [FromBody] IntegrationRequest request,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Set client ID from claims if not provided
            if (string.IsNullOrEmpty(request.ClientId))
            {
                request.ClientId = User.FindFirst("client_id")?.Value ?? "unknown";
            }

            var response = await _integrationService.ExecuteAsync(request, cancellationToken);
            
            // Add rate limit headers
            var rateLimitInfo = await _rateLimitService.GetLimitInfoAsync(
                request.ClientId, request.Endpoint, cancellationToken);
            
            Response.Headers.Add("X-RateLimit-Limit", rateLimitInfo.Limit.ToString());
            Response.Headers.Add("X-RateLimit-Remaining", rateLimitInfo.Remaining.ToString());
            Response.Headers.Add("X-RateLimit-Reset", rateLimitInfo.ResetTime.ToString("O"));

            return response.StatusCode switch
            {
                200 => Ok(response),
                400 => BadRequest(response),
                401 => Unauthorized(response),
                403 => Forbid(),
                404 => NotFound(response),
                429 => StatusCode(429, response),
                500 => StatusCode(500, response),
                503 => StatusCode(503, response),
                _ => StatusCode(response.StatusCode, response)
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing integration request");
            return StatusCode(500, new IntegrationResponse
            {
                RequestId = request.RequestId,
                IsSuccess = false,
                StatusCode = 500,
                ErrorMessage = "Internal server error"
            });
        }
    }

    [HttpGet("providers")]
    public async Task<ActionResult<IEnumerable<string>>> GetProviders()
    {
        var providers = await _integrationService.GetAvailableProvidersAsync();
        return Ok(providers);
    }

    [HttpGet("health/{provider}")]
    public async Task<ActionResult<object>> CheckProviderHealth(
        string provider,
        CancellationToken cancellationToken = default)
    {
        var isHealthy = await _integrationService.IsHealthyAsync(provider, cancellationToken);
        
        var result = new
        {
            Provider = provider,
            IsHealthy = isHealthy,
            Timestamp = DateTime.UtcNow
        };

        return isHealthy ? Ok(result) : StatusCode(503, result);
    }

    [HttpPost("batch")]
    public async Task<ActionResult<IEnumerable<IntegrationResponse>>> ExecuteBatch(
        [FromBody] IEnumerable<IntegrationRequest> requests,
        CancellationToken cancellationToken = default)
    {
        var tasks = requests.Select(async request =>
        {
            if (string.IsNullOrEmpty(request.ClientId))
            {
                request.ClientId = User.FindFirst("client_id")?.Value ?? "unknown";
            }
            
            return await _integrationService.ExecuteAsync(request, cancellationToken);
        });

        var responses = await Task.WhenAll(tasks);
        return Ok(responses);
    }
}