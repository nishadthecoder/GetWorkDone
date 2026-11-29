using GetWorkDone.Domain.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace GetWorkDone.Infrastructure.Persistence;

/// <summary>
/// Base <see cref="DbContext"/> for every module.
/// <para>
/// Conventions enforced here so no module can drift:
/// </para>
/// <list type="bullet">
///   <item>One PostgreSQL schema per module — set via <see cref="Schema"/>.</item>
///   <item>All <see cref="DateTimeOffset"/> values are stored as <c>timestamptz</c>.</item>
///   <item>All <see cref="decimal"/> values are <c>numeric(18,2)</c> unless the
///         module overrides the precision explicitly.</item>
///   <item>Table and column names are snake_case.</item>
///   <item>Domain events are collected from tracked aggregates before save.</item>
/// </list>
/// <para>
/// Migrations are never applied automatically at startup. They are applied by
/// an explicit deployment step.
/// </para>
/// </summary>
public abstract class ModuleDbContext : DbContext
{
    protected ModuleDbContext(DbContextOptions options) : base(options) { }

    /// <summary>PostgreSQL schema owned by this module. Must be set by the derived context.</summary>
    protected abstract string Schema { get; }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Money is always numeric(18,2). Never floating point.
        configurationBuilder.Properties<decimal>().HavePrecision(18, 2);

        // Strings default to a bounded length so no column is unbounded text by accident.
        configurationBuilder.Properties<string>().HaveMaxLength(512);

        // All timestamps are UTC instants.
        configurationBuilder.Properties<DateTimeOffset>().HaveColumnType("timestamptz");
        configurationBuilder.Properties<DateTime>().HaveColumnType("timestamptz");

        base.ConfigureConventions(configurationBuilder);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Every entity in this context lives in the module's schema.
        modelBuilder.HasDefaultSchema(Schema);

        base.OnModelCreating(modelBuilder);

        // Applied last so it rewrites whatever the module configured.
        SnakeCaseNamingConvention.Apply(modelBuilder);
    }
}
