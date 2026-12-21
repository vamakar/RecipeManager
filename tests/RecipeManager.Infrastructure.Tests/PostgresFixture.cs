using Microsoft.EntityFrameworkCore;
using RecipeManager.Infrastructure.Data;
using Testcontainers.PostgreSql;

namespace RecipeManager.Infrastructure.Tests;

/// <summary>
/// Поднимает PostgreSQL в контейнере и применяет миграции один раз на всю коллекцию тестов.
/// </summary>
public sealed class PostgresFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgres:17-alpine")
        .WithDatabase("recipemanager_test")
        .WithUsername("test")
        .WithPassword("test")
        .Build();

    public string ConnectionString { get; private set; } = null!;

    public RecipeDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<RecipeDbContext>().UseNpgsql(ConnectionString).Options);

    public async ValueTask InitializeAsync()
    {
        await _container.StartAsync();
        ConnectionString = _container.GetConnectionString();

        await using var db = CreateContext();
        await db.Database.MigrateAsync();
    }

    public async ValueTask DisposeAsync()
    {
        await _container.DisposeAsync();
    }

    /// <summary>Очищает все таблицы и сбрасывает identity-счётчики между тестами.</summary>
    public async Task ResetAsync()
    {
        await using var db = CreateContext();
        await db.Database.ExecuteSqlRawAsync(
            """
            TRUNCATE TABLE "RecipeCategories", "RecipeIngredients", "Ingredients", "Categories", "Recipes"
            RESTART IDENTITY CASCADE
            """);
    }
}
