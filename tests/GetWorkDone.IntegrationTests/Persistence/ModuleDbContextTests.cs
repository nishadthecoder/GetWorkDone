using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Testcontainers.PostgreSql;

namespace GetWorkDone.IntegrationTests.Persistence;

/// <summary>
/// Proves the EF Core baseline works against a real PostgreSQL instance:
/// schema-per-module mapping, snake_case naming, numeric(18,2) money columns
/// and timestamptz timestamps.
/// </summary>
public sealed class ModuleDbContextTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgis/postgis:17-3.5")
        .WithDatabase("gwd_test")
        .WithUsername("gwd")
        .WithPassword("testonly")
        .Build();

    public async Task InitializeAsync() => await _postgres.StartAsync();

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task Model_UsesModuleSchema_AndSnakeCaseNames()
    {
        await using var context = CreateContext();

        var entityType = context.Model.FindEntityType(typeof(TestWidget))!;

        entityType.GetSchema().Should().Be("booking");
        entityType.GetTableName().Should().Be("test_widget");

        var priceProperty = entityType.FindProperty(nameof(TestWidget.UnitPrice))!;
        priceProperty.GetColumnName().Should().Be("unit_price");
        priceProperty.GetPrecision().Should().Be(18);
        priceProperty.GetScale().Should().Be(2);

        var createdAtProperty = entityType.FindProperty(nameof(TestWidget.CreatedAt))!;
        createdAtProperty.GetColumnType().Should().Be("timestamptz");
    }

    [Fact]
    public async Task Schema_CanBeCreated_AndMoneyRoundTripsExactly()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();

        var widget = new TestWidget
        {
            Id = Guid.CreateVersion7(),
            Name = "Standard clean",
            UnitPrice = 1234.56m,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        context.Widgets.Add(widget);
        await context.SaveChangesAsync();

        await using var readContext = CreateContext();
        var loaded = await readContext.Widgets.SingleAsync(w => w.Id == widget.Id);

        // Exact decimal round-trip: no floating point drift.
        loaded.UnitPrice.Should().Be(1234.56m);
        loaded.Name.Should().Be("Standard clean");
    }

    [Fact]
    public async Task MoneyColumn_IsNumeric18_2_InDatabase()
    {
        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();

        await using var connection = new NpgsqlConnection(_postgres.GetConnectionString());
        await connection.OpenAsync();

        await using var command = new NpgsqlCommand(
            """
            SELECT data_type, numeric_precision, numeric_scale
            FROM information_schema.columns
            WHERE table_schema = 'booking'
              AND table_name = 'test_widget'
              AND column_name = 'unit_price'
            """,
            connection);

        await using var reader = await command.ExecuteReaderAsync();
        (await reader.ReadAsync()).Should().BeTrue();

        reader.GetString(0).Should().Be("numeric");
        reader.GetInt32(1).Should().Be(18);
        reader.GetInt32(2).Should().Be(2);
    }

    private TestDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<TestDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options;

        return new TestDbContext(options);
    }
}
