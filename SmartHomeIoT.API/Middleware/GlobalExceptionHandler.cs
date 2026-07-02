// File: SmartHomeIoT.API/Middleware/GlobalExceptionHandler.cs

namespace SmartHomeIoT.API.Middleware;

using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using SmartHomeIoT.Core.Exceptions;
using System;
using System.Text.Json;
using System.Threading.Tasks;

/// <summary>
/// Global exception handling middleware
/// 
/// Middleware Concepts:
/// 1. Processes HTTP requests in a pipeline
/// 2. Each middleware can handle the request and/or response
/// 3. Order matters - exceptions should be caught early
/// 
/// Benefits:
/// 1. Centralized error handling
/// 2. Consistent error responses
/// 3. Logging all exceptions
/// 4. Clean controller code
/// </summary>
public class GlobalExceptionHandler
{
    private readonly RequestDelegate _next;  // Next middleware in pipeline
    private readonly ILogger<GlobalExceptionHandler> _logger;

    public GlobalExceptionHandler(RequestDelegate next, ILogger<GlobalExceptionHandler> logger)
    {
        _next = next;
        _logger = logger;
    }

    /// <summary>
    /// Invokes the middleware
    /// 
    /// This is called for every request
    /// </summary>
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            // Call the next middleware in the pipeline
            // If no exception occurs, the request continues normally
            await _next(context);
        }
        catch (Exception ex)
        {
            // Log the exception
            _logger.LogError(ex, "An unhandled exception occurred");

            // Handle the exception and return a proper response
            await HandleExceptionAsync(context, ex);
        }
    }

    /// <summary>
    /// Handles exceptions and creates appropriate HTTP responses
    /// </summary>
    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        // Default values
        int statusCode = StatusCodes.Status500InternalServerError;
        string title = "Internal Server Error";
        string detail = "An unexpected error occurred. Please try again later.";

        // Determine status code based on exception type
        switch (exception)
        {
            case NotFoundException notFoundEx:
                statusCode = StatusCodes.Status404NotFound;
                title = "Resource Not Found";
                detail = notFoundEx.Message;
                break;

            case ValidationException validationEx:
                statusCode = StatusCodes.Status400BadRequest;
                title = "Validation Error";
                detail = validationEx.Message;
                break;

            case UnauthorizedAccessException:
                statusCode = StatusCodes.Status401Unauthorized;
                title = "Unauthorized";
                detail = "You are not authorized to perform this action";
                break;

            case ArgumentException argEx:
                statusCode = StatusCodes.Status400BadRequest;
                title = "Invalid Argument";
                detail = argEx.Message;
                break;

                // Add more custom exceptions as needed
        }

        // Create error response
        var errorResponse = new
        {
            status = statusCode,
            title = title,
            detail = detail,
            timestamp = DateTime.UtcNow,
            // Include validation errors if any
            errors = (exception as ValidationException)?.Errors ?? new Dictionary<string, string>(),
            // Include reference ID for tracking (optional)
            referenceId = Guid.NewGuid().ToString()
        };

        // Set response properties
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        // Serialize and write response
        var jsonResponse = JsonSerializer.Serialize(errorResponse, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            WriteIndented = true
        });

        await context.Response.WriteAsync(jsonResponse);
    }
}

/// <summary>
/// Extension method for registering the global exception handler
/// </summary>
public static class GlobalExceptionHandlerExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandler(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<GlobalExceptionHandler>();
    }
}