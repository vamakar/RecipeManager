namespace RecipeManager.Infrastructure.Tests;

/// <summary>Коллекция тестов, использующая общий контейнер PostgreSQL. Выполняется последовательно.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
