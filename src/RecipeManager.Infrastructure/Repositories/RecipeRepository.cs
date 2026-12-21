using Microsoft.EntityFrameworkCore;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Entities;
using RecipeManager.Infrastructure.Data;

namespace RecipeManager.Infrastructure.Repositories;

public sealed class RecipeRepository(RecipeDbContext db) : IRecipeRepository
{
    public async Task<Recipe?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await db.Recipes
            .Include(r => r.Ingredients).ThenInclude(ri => ri.Ingredient)
            .Include(r => r.Categories)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);
    }

    public async Task<PagedResult<Recipe>> SearchAsync(RecipeFilter filter, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(filter);

        var query = db.Recipes
            .AsNoTracking()
            .Include(r => r.Categories)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var pattern = $"%{filter.Search.Trim()}%";
            query = query.Where(r => EF.Functions.ILike(r.Title, pattern));
        }

        if (filter.CategoryId is { } categoryId)
        {
            query = query.Where(r => r.Categories.Any(c => c.Id == categoryId));
        }

        if (filter.IngredientId is { } ingredientId)
        {
            query = query.Where(r => r.Ingredients.Any(ri => ri.IngredientId == ingredientId));
        }

        if (filter.MaxTotalTimeMinutes is { } maxTotal)
        {
            query = query.Where(r => r.PrepTimeMinutes + r.CookTimeMinutes <= maxTotal);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(r => r.CreatedAt)
            .ThenBy(r => r.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        return new PagedResult<Recipe>(items, totalCount, filter.Page, filter.PageSize);
    }

    public Task AddAsync(Recipe recipe, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        db.Recipes.Add(recipe);
        return Task.CompletedTask;
    }

    public void Remove(Recipe recipe)
    {
        ArgumentNullException.ThrowIfNull(recipe);
        db.Recipes.Remove(recipe);
    }
}
