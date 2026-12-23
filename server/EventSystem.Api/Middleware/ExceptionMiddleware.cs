using System.Text.Json;
using EventSystem.Api.Exceptions;
using EventSystem.Api.Helpers;
using Microsoft.EntityFrameworkCore;

namespace EventSystem.Api.Middleware;

public class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;
    private readonly IHostEnvironment _env;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger, IHostEnvironment env)
    {
        _next = next;
        _logger = logger;
        _env = env;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (AppException ex)
        {
            _logger.LogWarning(ex, "Handled application exception: {Message}", ex.Message);
            await WriteErrorAsync(context, ex.StatusCode, ex.Message, ex.Errors);
        }
        catch (DbUpdateException ex)
        {
            _logger.LogWarning(ex, "Database update error occurred.");
            var (statusCode, message) = MapDbException(ex);
            await WriteErrorAsync(context, statusCode, message, new Dictionary<string, string[]>());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception occurred.");
            var message = _env.IsDevelopment()
                ? $"An unexpected error occurred: {ex.Message}"
                : "An unexpected server error occurred. Please try again later.";
            await WriteErrorAsync(context, StatusCodes.Status500InternalServerError, message, new Dictionary<string, string[]>());
        }
    }

    private static (int StatusCode, string Message) MapDbException(DbUpdateException ex)
    {
        var innerMessage = ex.InnerException?.Message ?? string.Empty;

        if (innerMessage.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase) ||
            innerMessage.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
            innerMessage.Contains("2601") || innerMessage.Contains("2627"))
        {
            return (StatusCodes.Status409Conflict, "A record with the same unique value already exists.");
        }

        if (innerMessage.Contains("CHECK constraint", StringComparison.OrdinalIgnoreCase))
        {
            return (StatusCodes.Status400BadRequest, "The provided data violates a database validation constraint.");
        }

        if (innerMessage.Contains("REFERENCE constraint", StringComparison.OrdinalIgnoreCase) ||
            innerMessage.Contains("FOREIGN KEY", StringComparison.OrdinalIgnoreCase))
        {
            return (StatusCodes.Status409Conflict, "This record is referenced by other data and cannot be modified or deleted.");
        }

        return (StatusCodes.Status500InternalServerError, "A database error occurred while saving changes.");
    }

    private static async Task WriteErrorAsync(
        HttpContext context,
        int statusCode,
        string message,
        Dictionary<string, string[]> errors)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = statusCode;

        var response = ApiResponse.Fail(message, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
