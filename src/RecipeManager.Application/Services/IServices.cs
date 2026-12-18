using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;

namespace RecipeManager.Application.Services;

public interface IRecipeService
{
    Task<RecipeDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResult<RecipeSummaryDto>> SearchAsync(RecipeFilter filter, CancellationToken cancellationToken = default);

    Task<RecipeDto> CreateAsync(SaveRecipeRequest request, CancellationToken cancellationToken = default);

    Task<RecipeDto> UpdateAsync(int id, SaveRecipeRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IIngredientService
{
    Task<IngredientDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IngredientDto>> ListAsync(string? search, CancellationToken cancellationToken = default);

    Task<IngredientDto> CreateAsync(SaveIngredientRequest request, CancellationToken cancellationToken = default);

    Task<IngredientDto> UpdateAsync(int id, SaveIngredientRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ICategoryService
{
    Task<CategoryDto> GetAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken = default);

    Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}
