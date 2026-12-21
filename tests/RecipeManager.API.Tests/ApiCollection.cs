namespace RecipeManager.API.Tests;

/// <summary>Общая тестовая фабрика для всех API-тестов; выполняются последовательно.</summary>
[CollectionDefinition(Name, DisableParallelization = true)]
public sealed class ApiCollection : ICollectionFixture<ApiFactory>
{
    public const string Name = "Api";
}
