using System.Reflection;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Tests;

/// <summary>Создание сущностей с заданным Id (в реальной жизни его назначает БД).</summary>
internal static class TestData
{
    public static Ingredient Ingredient(int id, string name) => WithId(Domain.Entities.Ingredient.Create(name), id);

    public static Category Category(int id, string name) => WithId(Domain.Entities.Category.Create(name), id);

    public static Recipe Recipe(int id, string title = "Борщ") =>
        WithId(Domain.Entities.Recipe.Create(title, "Варить", 4, 10, 20, createdAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)), id);

    private static T WithId<T>(T entity, int id)
        where T : class
    {
        typeof(T).GetProperty("Id", BindingFlags.Public | BindingFlags.Instance)!
            .SetValue(entity, id);
        return entity;
    }
}
