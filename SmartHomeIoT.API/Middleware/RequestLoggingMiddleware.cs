// File: SmartHomeIoT.API/Middleware/RequestLoggingMiddleware.cs

namespace SmartHomeIoT.API.Middleware;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using System;
using System.Diagnostics;
using System.Threading.Tasks;

/// <summary>
/// Middleware for logging all HTTP requests
/// 
/// Features:
/// 1. Logs request method, path, and query string
/// 2. Measures request duration
/// 3. Logs response status code
/// 4. Helps with debugging and monitoring
/// </summary>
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
        // Skip logging for health checks (reduce noise)
        if (context.Request.Path.StartsWithSegments("/health"))
        {
            await _next(context);
            return;
        }

        // Start timer
        var stopwatch = Stopwatch.StartNew();
        var requestId = Guid.NewGuid().ToString();

        // Log request details
        _logger.LogInformation(
            "Request {RequestId} started: {Method} {Path} {QueryString} from {IP}",
            requestId,
            context.Request.Method,
            context.Request.Path,
            context.Request.QueryString,
            context.Connection.RemoteIpAddress);

        try
        {
            // Call next middleware
            await _next(context);

            // Stop timer
            stopwatch.Stop();

            // Log response details
            _logger.LogInformation(
                "Request {RequestId} completed: {StatusCode} in {ElapsedMilliseconds}ms",
                requestId,
                context.Response.StatusCode,
                stopwatch.ElapsedMilliseconds);
        }
        catch (Exception ex)
        {
            // Log exception
            stopwatch.Stop();
            _logger.LogError(
                ex,
                "Request {RequestId} failed: {ErrorMessage} after {ElapsedMilliseconds}ms",
                requestId,
                ex.Message,
                stopwatch.ElapsedMilliseconds);

            throw;  // Re-throw to let the global exception handler handle it
        }
    }
}