using System.Diagnostics;
using System.Text;

namespace IntegrationGateway.Api.Middleware;

public class RequestLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;

    public RequestLoggingMiddleware(RequestDelegate next, ILogger<RequestLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var requestId = Guid.NewGuid().ToString();
        context.Items["RequestId"] = requestId;

        var stopwatch = Stopwatch.StartNew();
        
        // Log request
        await LogRequestAsync(context, requestId);

        // Capture response
        var originalResponseBodyStream = context.Response.Body;
        using var responseBodyStream = new MemoryStream();
        context.Response.Body = responseBodyStream;

        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            
            // Log response
            await LogResponseAsync(context, requestId, stopwatch.ElapsedMilliseconds);
            
            // Copy response back
            responseBodyStream.Seek(0, SeekOrigin.Begin);
            await responseBodyStream.CopyToAsync(originalResponseBodyStream);
            context.Response.Body = originalResponseBodyStream;
        }
    }

    private async Task LogRequestAsync(HttpContext context, string requestId)
    {
        try
        {
            var request = context.Request;
            var clientId = context.User?.FindFirst("client_id")?.Value ?? "anonymous";
            
            _logger.LogInformation(
                "Request {RequestId} started: {Method} {Path} from client {ClientId} at {Timestamp}",
                requestId,
                request.Method,
                request.Path + request.QueryString,
                clientId,
                DateTime.UtcNow);

            // Log request body for POST/PUT requests (be careful with sensitive data)
            if (request.Method == "POST" || request.Method == "PUT")
            {
                request.EnableBuffering();
                var body = await ReadRequestBodyAsync(request);
                if (!string.IsNullOrEmpty(body) && body.Length < 1000) // Only log small bodies
                {
                    _logger.LogDebug("Request {RequestId} body: {Body}", requestId, body);
                }
                request.Body.Position = 0;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging request {RequestId}", requestId);
        }
    }

    private async Task LogResponseAsync(HttpContext context, string requestId, long elapsedMs)
    {
        try
        {
            var response = context.Response;
            
            _logger.LogInformation(
                "Request {RequestId} completed: {StatusCode} in {ElapsedMs}ms",
                requestId,
                response.StatusCode,
                elapsedMs);

            // Log response body for errors
            if (response.StatusCode >= 400)
            {
                context.Response.Body.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
                if (!string.IsNullOrEmpty(responseBody) && responseBody.Length < 1000)
                {
                    _logger.LogWarning("Request {RequestId} error response: {Body}", requestId, responseBody);
                }
                context.Response.Body.Seek(0, SeekOrigin.Begin);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error logging response for request {RequestId}", requestId);
        }
    }

    private static async Task<string> ReadRequestBodyAsync(HttpRequest request)
    {
        using var reader = new StreamReader(request.Body, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }
}