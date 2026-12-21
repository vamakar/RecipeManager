using Microsoft.EntityFrameworkCore;
using RecipeManager.Application.Abstractions;
using RecipeManager.Domain.Entities;
using RecipeManager.Infrastructure.Data;

namespace RecipeManager.Infrastructure.Repositories;

public sealed class IngredientRepository(RecipeDbContext db) : IIngredientRepository
{
    public Task<Ingredient?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Ingredients.FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Ingredient>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await db.Ingredients
            .Where(i => ids.Contains(i.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<Ingredient?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default) =>
        db.Ingredients.FirstOrDefaultAsync(i => i.NormalizedName == normalizedName, cancellationToken);

    public async Task<IReadOnlyList<Ingredient>> ListAsync(string? search, CancellationToken cancellationToken = default)
    {
        var query = db.Ingredients.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search.Trim()}%";
            query = query.Where(i => EF.Functions.ILike(i.Name, pattern));
        }

        return await query
            .OrderBy(i => i.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsUsedAsync(int id, CancellationToken cancellationToken = default) =>
        db.RecipeIngredients.AnyAsync(ri => ri.IngredientId == id, cancellationToken);

    public Task AddAsync(Ingredient ingredient, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(ingredient);
        db.Ingredients.Add(ingredient);
        return Task.CompletedTask;
    }

    public void Remove(Ingredient ingredient)
    {
        ArgumentNullException.ThrowIfNull(ingredient);
        db.Ingredients.Remove(ingredient);
    }
}
