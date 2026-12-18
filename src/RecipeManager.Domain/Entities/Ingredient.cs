using RecipeManager.Domain.Common;

namespace RecipeManager.Domain.Entities;

/// <summary>
/// Ингредиент справочника. Уникален по нормализованному названию.
/// </summary>
public sealed class Ingredient
{
    public const int NameMaxLength = 100;

    private Ingredient()
    {
        Name = null!;
        NormalizedName = null!;
    }

    public int Id { get; private set; }

    public string Name { get; private set; }

    /// <summary>Название в нижнем регистре для уникального индекса в БД.</summary>
    public string NormalizedName { get; private set; }

    public static Ingredient Create(string name)
    {
        var trimmed = Guard.Required(name, "Название ингредиента", NameMaxLength);

        return new Ingredient
        {
            Name = trimmed,
            NormalizedName = NameNormalization.Normalize(trimmed),
        };
    }

    public void Rename(string name)
    {
        var trimmed = Guard.Required(name, "Название ингредиента", NameMaxLength);
        Name = trimmed;
        NormalizedName = NameNormalization.Normalize(trimmed);
    }
}
