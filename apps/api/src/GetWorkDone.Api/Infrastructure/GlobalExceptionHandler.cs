using System.Text.Json;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace GetWorkDone.Api.Infrastructure;

/// <summary>
/// Converts unhandled exceptions into ProblemDetails without leaking internals.
/// The correlation id is returned so support can find the matching log entry.
/// </summary>
public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private static readonly Action<ILogger, string, string?, string, Exception> LogUnhandledException =
        LoggerMessage.Define<string, string?, string>(
            LogLevel.Error,
            new EventId(1000, nameof(GlobalExceptionHandler)),
            "Unhandled exception. TraceId={TraceId} Path={Path} Method={Method}");

    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IHostEnvironment _environment;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IHostEnvironment environment)
    {
        _logger = logger;
        _environment = environment;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var traceId = httpContext.TraceIdentifier;

        LogUnhandledException(
            _logger,
            traceId,
            httpContext.Request.Path.Value,
            httpContext.Request.Method,
            exception);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status500InternalServerError,
            Title = "Server error",
            Detail = "An unexpected error occurred. Quote the trace id when contacting support.",
            Type = "https://httpstatuses.io/500",
        };

        problem.Extensions["traceId"] = traceId;

        // Only in Development do we surface the exception type, never the message
        // or stack trace, and never in a deployed environment.
        if (_environment.IsDevelopment())
        {
            problem.Extensions["exceptionType"] = exception.GetType().Name;
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";

        await httpContext.Response.WriteAsync(
            JsonSerializer.Serialize(problem, JsonSerializerOptions.Web),
            cancellationToken);

        return true;
    }
}
