using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Infrastructure.Configurations;

public sealed class RecipeConfiguration : IEntityTypeConfiguration<Recipe>
{
    public void Configure(EntityTypeBuilder<Recipe> builder)
    {
        builder.ToTable("Recipes", table =>
        {
            table.HasCheckConstraint("CK_Recipes_Servings_Positive", "\"Servings\" > 0");
            table.HasCheckConstraint("CK_Recipes_PrepTime_NonNegative", "\"PrepTimeMinutes\" >= 0");
            table.HasCheckConstraint("CK_Recipes_CookTime_NonNegative", "\"CookTimeMinutes\" >= 0");
        });

        builder.HasKey(r => r.Id);

        builder.Property(r => r.Title).IsRequired().HasMaxLength(Recipe.TitleMaxLength);
        builder.Property(r => r.Description).HasMaxLength(Recipe.DescriptionMaxLength);
        builder.Property(r => r.Instructions).IsRequired().HasMaxLength(Recipe.InstructionsMaxLength);
        builder.Property(r => r.Servings).IsRequired();
        builder.Property(r => r.PrepTimeMinutes).IsRequired();
        builder.Property(r => r.CookTimeMinutes).IsRequired();
        builder.Property(r => r.CreatedAt).IsRequired();
        builder.Property(r => r.UpdatedAt);

        // Состав рецепта: один-ко-многим через RecipeIngredient.
        builder.HasMany(r => r.Ingredients)
            .WithOne(ri => ri.Recipe)
            .HasForeignKey(ri => ri.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Категории: многие-ко-многим через теневую связующую таблицу.
        builder.HasMany(r => r.Categories)
            .WithMany()
            .UsingEntity<Dictionary<string, object>>(
                "RecipeCategory",
                right => right.HasOne<Category>().WithMany().HasForeignKey("CategoryId").OnDelete(DeleteBehavior.Cascade),
                left => left.HasOne<Recipe>().WithMany().HasForeignKey("RecipeId").OnDelete(DeleteBehavior.Cascade),
                join =>
                {
                    join.ToTable("RecipeCategories");
                    join.HasKey("RecipeId", "CategoryId");
                });
    }
}
