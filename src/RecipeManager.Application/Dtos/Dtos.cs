using RecipeManager.Domain.Units;

namespace RecipeManager.Application.Dtos;

// ---------- Запросы ----------

/// <summary>Строка состава в запросе на создание/изменение рецепта.</summary>
public sealed record RecipeIngredientInput
{
    public int IngredientId { get; init; }

    /// <summary>null — «по вкусу».</summary>
    public decimal? Quantity { get; init; }

    public Unit Unit { get; init; } = Unit.None;

    public string? Note { get; init; }
}

/// <summary>Запрос на создание рецепта или его полную замену (PUT).</summary>
public sealed record SaveRecipeRequest
{
    public string Title { get; init; } = string.Empty;

    public string? Description { get; init; }

    public string Instructions { get; init; } = string.Empty;

    public int Servings { get; init; }

    public int PrepTimeMinutes { get; init; }

    public int CookTimeMinutes { get; init; }

    public IReadOnlyList<RecipeIngredientInput> Ingredients { get; init; } = [];

    public IReadOnlyList<int> CategoryIds { get; init; } = [];
}

public sealed record SaveIngredientRequest(string Name);

public sealed record SaveCategoryRequest(string Name);

/// <summary>Параметры поиска рецептов.</summary>
public sealed record RecipeFilter
{
    public const int MaxPageSize = 100;

    /// <summary>Подстрока в названии (без учёта регистра).</summary>
    public string? Search { get; init; }

    public int? CategoryId { get; init; }

    public int? IngredientId { get; init; }

    /// <summary>Максимальное общее время (подготовка + приготовление).</summary>
    public int? MaxTotalTimeMinutes { get; init; }

    public int Page { get; init; } = 1;

    public int PageSize { get; init; } = 20;
}

// ---------- Ответы ----------

public sealed record IngredientDto(int Id, string Name);

public sealed record CategoryDto(int Id, string Name);

public sealed record RecipeIngredientDto(
    int IngredientId,
    string IngredientName,
    decimal? Quantity,
    Unit Unit,
    string? Note,
    int Order);

public sealed record RecipeDto(
    int Id,
    string Title,
    string? Description,
    string Instructions,
    int PrepTimeMinutes,
    int CookTimeMinutes,
    int TotalTimeMinutes,
    int Servings,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt,
    IReadOnlyList<RecipeIngredientDto> Ingredients,
    IReadOnlyList<CategoryDto> Categories);

/// <summary>Краткое представление рецепта для списков.</summary>
public sealed record RecipeSummaryDto(
    int Id,
    string Title,
    string? Description,
    int TotalTimeMinutes,
    int Servings,
    DateTimeOffset CreatedAt,
    IReadOnlyList<CategoryDto> Categories);
