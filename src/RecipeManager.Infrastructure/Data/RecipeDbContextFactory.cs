using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RecipeManager.Infrastructure.Data;

/// <summary>
/// Фабрика для дизайн-тайма (миграции через <c>dotnet ef</c>).
/// Строку подключения берёт из переменной окружения RECIPEMANAGER_CONNECTION,
/// иначе использует значение из docker-compose (localhost:5433).
/// </summary>
public sealed class RecipeDbContextFactory : IDesignTimeDbContextFactory<RecipeDbContext>
{
    private const string DefaultConnectionString =
        "Host=localhost;Port=5433;Database=recipemanager;Username=recipemanager;Password=recipe_dev_pwd";

    public RecipeDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("RECIPEMANAGER_CONNECTION")
            ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<RecipeDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new RecipeDbContext(options);
    }
}
