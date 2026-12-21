using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Infrastructure.Configurations;

public sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        builder.ToTable("Ingredients");

        builder.HasKey(i => i.Id);

        builder.Property(i => i.Name).IsRequired().HasMaxLength(Ingredient.NameMaxLength);
        builder.Property(i => i.NormalizedName).IsRequired().HasMaxLength(Ingredient.NameMaxLength);

        // Регистронезависимая уникальность названия.
        builder.HasIndex(i => i.NormalizedName).IsUnique();
    }
}
