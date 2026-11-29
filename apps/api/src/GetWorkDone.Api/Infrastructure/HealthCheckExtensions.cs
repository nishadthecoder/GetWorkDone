using GetWorkDone.Api.Configuration;
using GetWorkDone.Infrastructure;
using GetWorkDone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GetWorkDone.Api.Infrastructure;

/// <summary>
/// Health checks. Liveness must never touch dependencies — it only proves the
/// process is running. Readiness proves the process can serve traffic.
/// </summary>
public static class HealthCheckExtensions
{
    public const string LiveTag = "live";
    public const string ReadyTag = "ready";

    public static IServiceCollection AddApiHealthChecks(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var database = configuration
            .GetSection(DatabaseOptions.SectionName)
            .Get<DatabaseOptions>();

        var redis = configuration
            .GetSection(RedisOptions.SectionName)
            .Get<RedisOptions>();

        var builder = services.AddHealthChecks();

        // Liveness: no dependency probes.
        builder.AddCheck("self", () => Microsoft.Extensions.Diagnostics.HealthChecks.HealthCheckResult.Healthy(), tags: [LiveTag]);

        if (!string.IsNullOrWhiteSpace(database?.ConnectionString))
        {
            builder.AddNpgSql(
                database.ConnectionString,
                name: "postgres",
                tags: [ReadyTag],
                timeout: TimeSpan.FromSeconds(5));
        }

        if (!string.IsNullOrWhiteSpace(redis?.ConnectionString))
        {
            builder.AddRedis(
                redis.ConnectionString,
                name: "redis",
                tags: [ReadyTag],
                timeout: TimeSpan.FromSeconds(5));
        }

        return services;
    }

    /// <summary>
    /// Maps health endpoints. Responses are deliberately terse: no connection
    /// strings, host names or exception text are exposed.
    /// </summary>
    public static WebApplication MapApiHealthChecks(this WebApplication app)
    {
        app.MapHealthChecks("/health/live", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(LiveTag),
            ResponseWriter = WriteResponse,
        });

        app.MapHealthChecks("/health/ready", new Microsoft.AspNetCore.Diagnostics.HealthChecks.HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains(ReadyTag),
            ResponseWriter = WriteResponse,
        });

        return app;
    }

    private static Task WriteResponse(HttpContext context, Microsoft.Extensions.Diagnostics.HealthChecks.HealthReport report)
    {
        context.Response.ContentType = "application/json";

        var payload = new
        {
            status = report.Status.ToString(),
            checks = report.Entries.Select(e => new
            {
                name = e.Key,
                status = e.Value.Status.ToString(),
            }),
        };

        return context.Response.WriteAsJsonAsync(payload);
    }
}
