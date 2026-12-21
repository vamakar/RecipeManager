using Microsoft.EntityFrameworkCore;
using RecipeManager.Application.Abstractions;
using RecipeManager.Domain.Entities;
using RecipeManager.Infrastructure.Data;

namespace RecipeManager.Infrastructure.Repositories;

public sealed class CategoryRepository(RecipeDbContext db) : ICategoryRepository
{
    public Task<Category?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Category>> GetByIdsAsync(
        IReadOnlyCollection<int> ids,
        CancellationToken cancellationToken = default)
    {
        if (ids.Count == 0)
        {
            return [];
        }

        return await db.Categories
            .Where(c => ids.Contains(c.Id))
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> GetByNormalizedNameAsync(string normalizedName, CancellationToken cancellationToken = default) =>
        db.Categories.FirstOrDefaultAsync(c => c.NormalizedName == normalizedName, cancellationToken);

    public async Task<IReadOnlyList<Category>> ListAsync(CancellationToken cancellationToken = default)
    {
        return await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<bool> IsUsedAsync(int id, CancellationToken cancellationToken = default) =>
        db.Recipes.AnyAsync(r => r.Categories.Any(c => c.Id == id), cancellationToken);

    public Task AddAsync(Category category, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(category);
        db.Categories.Add(category);
        return Task.CompletedTask;
    }

    public void Remove(Category category)
    {
        ArgumentNullException.ThrowIfNull(category);
        db.Categories.Remove(category);
    }
}
