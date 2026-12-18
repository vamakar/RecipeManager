using RecipeManager.Domain.Common;
using RecipeManager.Domain.Units;

namespace RecipeManager.Domain.Entities;

/// <summary>
/// Агрегат рецепта. Инварианты проверяются при создании и любом изменении,
/// поэтому невалидный рецепт нельзя сохранить в БД.
/// </summary>
public sealed class Recipe
{
    public const int TitleMaxLength = 200;
    public const int DescriptionMaxLength = 2000;
    public const int InstructionsMaxLength = 20000;

    private readonly List<RecipeIngredient> _ingredients = [];
    private readonly List<Category> _categories = [];

    private Recipe()
    {
        Title = null!;
        Instructions = null!;
    }

    public int Id { get; private set; }

    public string Title { get; private set; }

    public string? Description { get; private set; }

    public string Instructions { get; private set; }

    public int PrepTimeMinutes { get; private set; }

    public int CookTimeMinutes { get; private set; }

    public int Servings { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public DateTimeOffset? UpdatedAt { get; private set; }

    public IReadOnlyCollection<RecipeIngredient> Ingredients => _ingredients;

    public IReadOnlyCollection<Category> Categories => _categories;

    /// <summary>Общее время: подготовка + приготовление.</summary>
    public int TotalTimeMinutes => PrepTimeMinutes + CookTimeMinutes;

    public static Recipe Create(
        string title,
        string instructions,
        int servings,
        int prepTimeMinutes,
        int cookTimeMinutes,
        string? description = null,
        DateTimeOffset? createdAt = null)
    {
        var recipe = new Recipe
        {
            CreatedAt = createdAt ?? DateTimeOffset.UtcNow,
        };

        recipe.ApplyDetails(title, description, instructions, servings, prepTimeMinutes, cookTimeMinutes);
        return recipe;
    }

    public void UpdateDetails(
        string title,
        string? description,
        string instructions,
        int servings,
        int prepTimeMinutes,
        int cookTimeMinutes,
        DateTimeOffset? updatedAt = null)
    {
        ApplyDetails(title, description, instructions, servings, prepTimeMinutes, cookTimeMinutes);
        Touch(updatedAt);
    }

    public RecipeIngredient AddIngredient(
        Ingredient ingredient,
        decimal? quantity = null,
        Unit unit = Unit.None,
        string? note = null,
        DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(ingredient);

        if (ContainsIngredient(ingredient))
        {
            throw new DomainException($"Ингредиент «{ingredient.Name}» уже добавлен в рецепт.");
        }

        var item = RecipeIngredient.Create(this, ingredient, quantity, unit, note, _ingredients.Count);
        _ingredients.Add(item);
        Touch(updatedAt);

        return item;
    }

    public void SetIngredientAmount(
        Ingredient ingredient,
        decimal? quantity,
        Unit unit,
        string? note = null,
        DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(ingredient);

        var item = FindIngredient(ingredient)
            ?? throw new DomainException($"Ингредиент «{ingredient.Name}» отсутствует в рецепте.");

        item.ApplyAmount(quantity, unit, note);
        Touch(updatedAt);
    }

    public void RemoveIngredient(Ingredient ingredient, DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(ingredient);

        var item = FindIngredient(ingredient)
            ?? throw new DomainException($"Ингредиент «{ingredient.Name}» отсутствует в рецепте.");

        _ingredients.Remove(item);
        ReindexIngredients();
        Touch(updatedAt);
    }

    /// <summary>
    /// Расставляет ингредиенты в заданном порядке. Список должен содержать
    /// ровно те ингредиенты, что уже есть в рецепте.
    /// </summary>
    public void ReorderIngredients(IReadOnlyList<Ingredient> orderedIngredients)
    {
        ArgumentNullException.ThrowIfNull(orderedIngredients);

        if (orderedIngredients.Count != _ingredients.Count)
        {
            throw new DomainException("Список для сортировки должен содержать все ингредиенты рецепта.");
        }

        var sorted = new List<RecipeIngredient>(orderedIngredients.Count);
        foreach (var ingredient in orderedIngredients)
        {
            var item = FindIngredient(ingredient)
                ?? throw new DomainException($"Ингредиент «{ingredient.Name}» отсутствует в рецепте.");

            if (sorted.Contains(item))
            {
                throw new DomainException($"Ингредиент «{ingredient.Name}» указан в списке дважды.");
            }

            sorted.Add(item);
        }

        _ingredients.Clear();
        _ingredients.AddRange(sorted);
        ReindexIngredients();
    }

    public void AddCategory(Category category, DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(category);

        if (ContainsCategory(category))
        {
            throw new DomainException($"Категория «{category.Name}» уже указана у рецепта.");
        }

        _categories.Add(category);
        Touch(updatedAt);
    }

    public void RemoveCategory(Category category, DateTimeOffset? updatedAt = null)
    {
        ArgumentNullException.ThrowIfNull(category);

        var existing = _categories.FirstOrDefault(item =>
            (category.Id != 0 && item.Id == category.Id) ||
            string.Equals(item.NormalizedName, category.NormalizedName, StringComparison.Ordinal));

        if (existing is null)
        {
            throw new DomainException($"Категория «{category.Name}» отсутствует у рецепта.");
        }

        _categories.Remove(existing);
        Touch(updatedAt);
    }

    private void ApplyDetails(
        string title,
        string? description,
        string instructions,
        int servings,
        int prepTimeMinutes,
        int cookTimeMinutes)
    {
        Title = Guard.Required(title, "Название рецепта", TitleMaxLength);
        Description = Guard.Optional(description, "Описание", DescriptionMaxLength);
        Instructions = Guard.Required(instructions, "Инструкция", InstructionsMaxLength);
        Servings = Guard.Positive(servings, "Количество порций");
        PrepTimeMinutes = Guard.NonNegative(prepTimeMinutes, "Время подготовки");
        CookTimeMinutes = Guard.NonNegative(cookTimeMinutes, "Время приготовления");
    }

    private bool ContainsIngredient(Ingredient ingredient) => FindIngredient(ingredient) is not null;

    private RecipeIngredient? FindIngredient(Ingredient ingredient) =>
        _ingredients.FirstOrDefault(item =>
            ReferenceEquals(item.Ingredient, ingredient) ||
            (ingredient.Id != 0 && item.IngredientId == ingredient.Id) ||
            string.Equals(item.Ingredient.NormalizedName, ingredient.NormalizedName, StringComparison.Ordinal));

    private bool ContainsCategory(Category category) =>
        _categories.Any(item =>
            (category.Id != 0 && item.Id == category.Id) ||
            string.Equals(item.NormalizedName, category.NormalizedName, StringComparison.Ordinal));

    private void ReindexIngredients()
    {
        for (var index = 0; index < _ingredients.Count; index++)
        {
            _ingredients[index].SetOrder(index);
        }
    }

    private void Touch(DateTimeOffset? updatedAt) => UpdatedAt = updatedAt ?? DateTimeOffset.UtcNow;
}
