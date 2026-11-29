using GetWorkDone.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace GetWorkDone.IntegrationTests.Persistence;

/// <summary>Minimal module context used to exercise the shared EF conventions.</summary>
internal sealed class TestDbContext(DbContextOptions<TestDbContext> options) : ModuleDbContext(options)
{
    protected override string Schema => "booking";

    public DbSet<TestWidget> Widgets => Set<TestWidget>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<TestWidget>(builder =>
        {
            builder.HasKey(w => w.Id);
            builder.Property(w => w.Name).HasMaxLength(200).IsRequired();
            builder.Property(w => w.UnitPrice).IsRequired();
            builder.Property(w => w.CreatedAt).IsRequired();
        });
    }
}

internal sealed class TestWidget
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal UnitPrice { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
