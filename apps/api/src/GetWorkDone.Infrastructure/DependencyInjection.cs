using GetWorkDone.Domain.SharedKernel;
using GetWorkDone.Infrastructure.Identity;
using GetWorkDone.Infrastructure.Persistence;
using GetWorkDone.Infrastructure.Persistence.Outbox;
using GetWorkDone.Infrastructure.Time;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace GetWorkDone.Infrastructure;

/// <summary>
/// Composition root for the infrastructure layer. Modules register their own
/// <see cref="DbContext"/> here; this method wires the cross-cutting pieces.
/// </summary>
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddScoped<DomainEventsToOutboxInterceptor>();

        return services;
    }

    /// <summary>
    /// Registers a module <see cref="DbContext"/> with the shared conventions:
    /// Npgsql provider, snake_case naming, outbox interceptor, no lazy loading,
    /// no automatic migrations.
    /// </summary>
    public static IServiceCollection AddModuleDbContext<TContext>(
        this IServiceCollection services,
        string connectionString)
        where TContext : ModuleDbContext
    {
        services.AddDbContext<TContext>((provider, options) =>
        {
            options
                .UseNpgsql(connectionString, npgsql =>
                {
                    npgsql.UseNetTopologySuite();
                    npgsql.EnableRetryOnFailure(maxRetryCount: 3);
                    npgsql.MigrationsHistoryTable("__ef_migrations_history");
                })
                .UseQueryTrackingBehavior(QueryTrackingBehavior.TrackAll)
                .AddInterceptors(provider.GetRequiredService<DomainEventsToOutboxInterceptor>());

            // Never log parameter values: they can contain personal data.
            options.EnableSensitiveDataLogging(false);
            options.EnableDetailedErrors(false);
        });

        return services;
    }
}
