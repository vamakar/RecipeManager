using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Infrastructure.Configurations;

public sealed class RecipeIngredientConfiguration : IEntityTypeConfiguration<RecipeIngredient>
{
    public void Configure(EntityTypeBuilder<RecipeIngredient> builder)
    {
        builder.ToTable("RecipeIngredients");

        builder.HasKey(ri => ri.Id);

        builder.Property(ri => ri.Quantity).HasPrecision(10, 3);
        builder.Property(ri => ri.Unit).HasConversion<string>().HasMaxLength(20);
        builder.Property(ri => ri.Note).HasMaxLength(RecipeIngredient.NoteMaxLength);
        builder.Property(ri => ri.Order).IsRequired();

        builder.HasOne(ri => ri.Recipe)
            .WithMany(r => r.Ingredients)
            .HasForeignKey(ri => ri.RecipeId)
            .OnDelete(DeleteBehavior.Cascade);

        // Ингредиент из справочника нельзя удалить, пока он используется в рецептах.
        builder.HasOne(ri => ri.Ingredient)
            .WithMany()
            .HasForeignKey(ri => ri.IngredientId)
            .OnDelete(DeleteBehavior.Restrict);

        // Один ингредиент встречается в рецепте не более одного раза.
        builder.HasIndex(ri => new { ri.RecipeId, ri.IngredientId }).IsUnique();
    }
}
