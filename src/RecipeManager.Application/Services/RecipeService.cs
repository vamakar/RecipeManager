using FluentValidation;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Mapping;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Services;

public sealed class RecipeService(
    IRecipeRepository recipes,
    IIngredientRepository ingredients,
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    IValidator<SaveRecipeRequest> saveValidator,
    IValidator<RecipeFilter> filterValidator,
    TimeProvider timeProvider) : IRecipeService
{
    public async Task<RecipeDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var recipe = await recipes.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Recipe), id);
        return recipe.ToDto();
    }

    public async Task<PagedResult<RecipeSummaryDto>> SearchAsync(RecipeFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);
        await filterValidator.ValidateAndThrowAsync(filter, cancellationToken);

        var page = await recipes.SearchAsync(filter, cancellationToken);
        return page.Map(recipe => recipe.ToSummaryDto());
    }

    public async Task<RecipeDto> CreateAsync(SaveRecipeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var ingredientMap = await LoadIngredientsAsync(request, cancellationToken);
        var categoryList = await LoadCategoriesAsync(request, cancellationToken);
        var now = timeProvider.GetUtcNow();

        var recipe = Recipe.Create(
            request.Title,
            request.Instructions,
            request.Servings,
            request.PrepTimeMinutes,
            request.CookTimeMinutes,
            request.Description,
            now);

        foreach (var input in request.Ingredients)
        {
            recipe.AddIngredient(ingredientMap[input.IngredientId], input.Quantity, input.Unit, input.Note, now);
        }

        foreach (var category in categoryList)
        {
            recipe.AddCategory(category, now);
        }

        await recipes.AddAsync(recipe, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Новый рецепт не считается изменённым: UpdatedAt остаётся пустым.
        return recipe.ToDto();
    }

    public async Task<RecipeDto> UpdateAsync(int id, SaveRecipeRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        await saveValidator.ValidateAndThrowAsync(request, cancellationToken);

        var recipe = await recipes.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Recipe), id);

        var ingredientMap = await LoadIngredientsAsync(request, cancellationToken);
        var categoryList = await LoadCategoriesAsync(request, cancellationToken);
        var now = timeProvider.GetUtcNow();

        recipe.UpdateDetails(
            request.Title,
            request.Description,
            request.Instructions,
            request.Servings,
            request.PrepTimeMinutes,
            request.CookTimeMinutes,
            now);

        SyncIngredients(recipe, request, ingredientMap, now);
        SyncCategories(recipe, categoryList, now);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return recipe.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var recipe = await recipes.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Recipe), id);

        recipes.Remove(recipe);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private static void SyncIngredients(
        Recipe recipe,
        SaveRecipeRequest request,
        Dictionary<int, Ingredient> ingredientMap,
        DateTimeOffset now)
    {
        var wantedIds = request.Ingredients.Select(i => i.IngredientId).ToHashSet();

        foreach (var obsolete in recipe.Ingredients.Where(i => !wantedIds.Contains(i.IngredientId)).ToList())
        {
            recipe.RemoveIngredient(obsolete.Ingredient, now);
        }

        var existingIds = recipe.Ingredients.Select(i => i.IngredientId).ToHashSet();

        foreach (var input in request.Ingredients)
        {
            var ingredient = ingredientMap[input.IngredientId];
            if (existingIds.Contains(input.IngredientId))
            {
                recipe.SetIngredientAmount(ingredient, input.Quantity, input.Unit, input.Note, now);
            }
            else
            {
                recipe.AddIngredient(ingredient, input.Quantity, input.Unit, input.Note, now);
            }
        }

        recipe.ReorderIngredients(request.Ingredients.Select(i => ingredientMap[i.IngredientId]).ToList());
    }

    private static void SyncCategories(Recipe recipe, IReadOnlyList<Category> wanted, DateTimeOffset now)
    {
        var wantedIds = wanted.Select(c => c.Id).ToHashSet();

        foreach (var obsolete in recipe.Categories.Where(c => !wantedIds.Contains(c.Id)).ToList())
        {
            recipe.RemoveCategory(obsolete, now);
        }

        var currentIds = recipe.Categories.Select(c => c.Id).ToHashSet();
        foreach (var category in wanted.Where(c => !currentIds.Contains(c.Id)))
        {
            recipe.AddCategory(category, now);
        }
    }

    private async Task<Dictionary<int, Ingredient>> LoadIngredientsAsync(SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        var ids = request.Ingredients.Select(i => i.IngredientId).Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await ingredients.GetByIdsAsync(ids, cancellationToken);
        var map = found.ToDictionary(i => i.Id);

        var missing = ids.Where(id => !map.ContainsKey(id)).ToList();
        if (missing.Count > 0)
        {
            throw new NotFoundException(nameof(Ingredient), string.Join(", ", missing));
        }

        return map;
    }

    private async Task<IReadOnlyList<Category>> LoadCategoriesAsync(SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        var ids = request.CategoryIds.Distinct().ToList();
        if (ids.Count == 0)
        {
            return [];
        }

        var found = await categories.GetByIdsAsync(ids, cancellationToken);
        var missing = ids.Where(id => found.All(c => c.Id != id)).ToList();
        if (missing.Count > 0)
        {
            throw new NotFoundException(nameof(Category), string.Join(", ", missing));
        }

        return found;
    }
}
