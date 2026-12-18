using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Abstractions;

/// <summary>Сохранение изменений одной транзакцией (реализует DbContext).</summary>
public interface IUnitOfWork
{
    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

public interface IRecipeRepository
{
    /// <summary>Рецепт вместе с ингредиентами и категориями; сущность отслеживается для изменения.</summary>
    Task<Recipe?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<PagedResult<Recipe>> SearchAsync(RecipeFilter filter, CancellationToken cancellationToken = default);

    Task AddAsync(Recipe recipe, CancellationToken cancellationToken = default);

    void Remove(Recipe recipe);
}

public interface IIngredientRepository
{
    Task<Ingredient?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Ingredient>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    Task<Ingredient?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Ingredient>> ListAsync(string? search, CancellationToken cancellationToken = default);

    /// <summary>Используется ли ингредиент хотя бы в одном рецепте.</summary>
    Task<bool> IsUsedAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(Ingredient ingredient, CancellationToken cancellationToken = default);

    void Remove(Ingredient ingredient);
}

public interface ICategoryRepository
{
    Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> GetByIdsAsync(IReadOnlyCollection<int> ids, CancellationToken cancellationToken = default);

    Task<Category?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default);

    /// <summary>Используется ли категория хотя бы в одном рецепте.</summary>
    Task<bool> IsUsedAsync(int id, CancellationToken cancellationToken = default);

    Task AddAsync(Category category, CancellationToken cancellationToken = default);

    void Remove(Category category);
}
