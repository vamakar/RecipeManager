using RecipeManager.Application.Abstractions;
using RecipeManager.Infrastructure.Data;

namespace RecipeManager.Infrastructure.Repositories;

/// <summary>Unit of Work поверх DbContext: одно сохранение на весь сценарий.</summary>
public sealed class UnitOfWork(RecipeDbContext db) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        db.SaveChangesAsync(cancellationToken);
}
