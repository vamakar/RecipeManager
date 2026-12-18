using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Mapping;

/// <summary>Ручной маппинг сущностей в DTO: сущности домена не выходят за пределы Application.</summary>
public static class Mappers
{
    public static IngredientDto ToDto(this Ingredient ingredient) => new(ingredient.Id, ingredient.Name);

    public static CategoryDto ToDto(this Category category) => new(category.Id, category.Name);

    public static RecipeDto ToDto(this Recipe recipe) => new(
        recipe.Id,
        recipe.Title,
        recipe.Description,
        recipe.Instructions,
        recipe.PrepTimeMinutes,
        recipe.CookTimeMinutes,
        recipe.TotalTimeMinutes,
        recipe.Servings,
        recipe.CreatedAt,
        recipe.UpdatedAt,
        recipe.Ingredients
            .OrderBy(item => item.Order)
            .Select(item => new RecipeIngredientDto(
                item.IngredientId,
                item.Ingredient.Name,
                item.Quantity,
                item.Unit,
                item.Note,
                item.Order))
            .ToList(),
        recipe.Categories.OrderBy(category => category.Name).Select(ToDto).ToList());

    public static RecipeSummaryDto ToSummaryDto(this Recipe recipe) => new(
        recipe.Id,
        recipe.Title,
        recipe.Description,
        recipe.TotalTimeMinutes,
        recipe.Servings,
        recipe.CreatedAt,
        recipe.Categories.OrderBy(category => category.Name).Select(ToDto).ToList());
}
