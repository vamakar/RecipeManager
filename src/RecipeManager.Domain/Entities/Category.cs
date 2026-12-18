using RecipeManager.Domain.Common;

namespace RecipeManager.Domain.Entities;

/// <summary>
/// Категория рецепта (например, «Десерты»). Уникальна по нормализованному названию.
/// </summary>
public sealed class Category
{
    public const int NameMaxLength = 80;

    private Category()
    {
        Name = null!;
        NormalizedName = null!;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Название в нижнем регистре для уникального индекса в БД.</summary>
    public string NormalizedName { get; private set; }

    public static Category Create(string name)
    {
        var trimmed = Guard.Required(name, "Название категории", NameMaxLength);

        return new Category
        {
            Name = trimmed,
            NormalizedName = NameNormalization.Normalize(trimmed),
        };
    }

    public void Rename(string name)
    {
        var trimmed = Guard.Required(name, "Название категории", NameMaxLength);
        Name = trimmed;
        NormalizedName = NameNormalization.Normalize(trimmed);
    }
}
