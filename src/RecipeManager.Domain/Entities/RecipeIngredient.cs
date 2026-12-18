using RecipeManager.Domain.Common;
using RecipeManager.Domain.Units;

namespace RecipeManager.Domain.Entities;

/// <summary>
/// Строка состава рецепта: сколько и чего нужно. Ссылается на рецепт и ингредиент.
/// Уникальность пары «рецепт + ингредиент» обеспечивается правилом домена
/// и уникальным индексом в БД.
/// </summary>
public sealed class RecipeIngredient
{
    public const int NoteMaxLength = 200;

    private RecipeIngredient()
    {
        Recipe = null!;
        Ingredient = null!;
    }

    public int Id { get; private set; }

    public int RecipeId { get; private set; }

    public int IngredientId { get; private set; }

    /// <summary>Количество; null — «по вкусу».</summary>
    public decimal? Quantity { get; private set; }

    public Unit Unit { get; private set; }

    public string? Note { get; private set; }

    /// <summary>Порядок в списке ингредиентов.</summary>
    public int Order { get; private set; }

    public Recipe Recipe { get; private set; }

    public Ingredient Ingredient { get; private set; }

    internal static RecipeIngredient Create(
        Recipe recipe,
        Ingredient ingredient,
        decimal? quantity,
        Unit unit,
        string? note,
        int order)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        ArgumentNullException.ThrowIfNull(ingredient);

        var item = new RecipeIngredient
        {
            Recipe = recipe,
            Ingredient = ingredient,
            RecipeId = recipe.Id,
            IngredientId = ingredient.Id,
            Order = Guard.NonNegative(order, "Порядковый номер"),
        };

        item.ApplyAmount(quantity, unit, note);
        return item;
    }

    internal void ApplyAmount(decimal? quantity, Unit unit, string? note)
    {
        var validatedQuantity = Guard.PositiveOrNull(quantity, "Количество");
        var validatedNote = Guard.Optional(note, "Примечание", NoteMaxLength);

        if (validatedQuantity is null && unit != Unit.None)
        {
            throw new DomainException("Единица измерения указана без количества.");
        }

        Quantity = validatedQuantity;
        Unit = validatedQuantity is null ? Unit.None : unit;
        Note = validatedNote;
    }

    internal void SetOrder(int order) => Order = Guard.NonNegative(order, "Порядковый номер");
}
