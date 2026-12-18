namespace RecipeManager.Domain.Units;

/// <summary>
/// Единицы измерения количества ингредиента.
/// Хранится в БД строкой, поэтому переименование значения — миграция данных.
/// </summary>
public enum Unit
{
    /// <summary>Не указана (например, «соль по вкусу»).</summary>
    None = 0,
    Gram = 1,
    Kilogram = 2,
    Milliliter = 3,
    Liter = 4,
    Piece = 5,
    Teaspoon = 6,
    Tablespoon = 7,
    Cup = 8,
    Pinch = 9,
    Slice = 10,
    Clove = 11,
}
