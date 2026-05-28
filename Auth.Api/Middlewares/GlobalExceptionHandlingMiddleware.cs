using System.Text.Json;
using Auth.Common.Exceptions;
using Auth.Common.Responses;

namespace Auth.Api.Middlewares;

public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleAsync(context, ex);
        }
    }

    private async Task HandleAsync(HttpContext context, Exception ex)
    {
        int statusCode;
        string message;
        IReadOnlyList<string>? errors = null;

        switch (ex)
        {
            case AuthException authEx:
                statusCode = authEx.StatusCode;
                message = authEx.Message;
                _logger.LogWarning(ex, "Handled AuthException: {Message}", ex.Message);
                break;

            case ArgumentException argEx:
                statusCode = StatusCodes.Status400BadRequest;
                message = argEx.Message;
                _logger.LogWarning(ex, "Handled ArgumentException: {Message}", ex.Message);
                break;

            default:
                statusCode = StatusCodes.Status500InternalServerError;
                message = "An unexpected error occurred.";
                if (_environment.IsDevelopment())
                {
                    errors = new[] { ex.GetType().Name, ex.Message };
                }
                _logger.LogError(ex, "Unhandled exception: {Message}", ex.Message);
                break;
        }

        if (context.Response.HasStarted)
        {
            _logger.LogError(ex, "Response already started; cannot write error envelope.");
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var envelope = ApiResponse.Fail(message, statusCode, errors);
        var json = JsonSerializer.Serialize(envelope, JsonOptions);
        await context.Response.WriteAsync(json);
    }
}
