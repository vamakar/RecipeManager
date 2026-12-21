using Microsoft.EntityFrameworkCore;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Infrastructure.Data;

/// <summary>
/// Контекст доступа к PostgreSQL. Конфигурация сущностей — в отдельных классах
/// <see cref="Configurations"/> и подключается через <c>ApplyConfigurationsFromAssembly</c>.
/// </summary>
public sealed class RecipeDbContext : DbContext
{
    public RecipeDbContext(DbContextOptions<RecipeDbContext> options)
        : base(options)
    {
    }

    public DbSet<Recipe> Recipes => Set<Recipe>();

    public DbSet<Ingredient> Ingredients => Set<Ingredient>();

    public DbSet<Category> Categories => Set<Category>();

    public DbSet<RecipeIngredient> RecipeIngredients => Set<RecipeIngredient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RecipeDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
