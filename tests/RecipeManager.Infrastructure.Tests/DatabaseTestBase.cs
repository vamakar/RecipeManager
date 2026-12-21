namespace RecipeManager.Infrastructure.Tests;

/// <summary>Базовый класс для интеграционных тестов: очищает БД перед каждым тестом.</summary>
public abstract class DatabaseTestBase(PostgresFixture fixture) : IAsyncLifetime
{
    protected PostgresFixture Fixture { get; } = fixture;

    public async ValueTask InitializeAsync() => await Fixture.ResetAsync();

    public ValueTask DisposeAsync() => default;
}
