using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using RecipeManager.Domain.Entities;
using RecipeManager.Domain.Units;
using RecipeManager.Infrastructure.Repositories;

namespace RecipeManager.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public sealed class RepositoryTests(PostgresFixture fixture) : DatabaseTestBase(fixture)
{
    [Fact]
    public async Task Recipe_roundtrip_saves_and_loads_with_ingredients_and_categories()
    {
        await using var write = Fixture.CreateContext();
        var ingredientRepo = new IngredientRepository(write);
        var categoryRepo = new CategoryRepository(write);
        var recipeRepo = new RecipeRepository(write);

        var salt = Ingredient.Create("Соль");
        var water = Ingredient.Create("Вода");
        await ingredientRepo.AddAsync(salt);
        await ingredientRepo.AddAsync(water);
        var soups = Category.Create("Супы");
        await categoryRepo.AddAsync(soups);
        await write.SaveChangesAsync();

        var recipe = Recipe.Create("Борщ", "Варить 40 минут", 4, 20, 40, "Суп");
        recipe.AddIngredient(salt, 5, Unit.Gram);
        recipe.AddIngredient(water, 1, Unit.Liter);
        recipe.AddCategory(soups);
        await recipeRepo.AddAsync(recipe);
        await write.SaveChangesAsync();

        var recipeId = recipe.Id;

        await using var read = Fixture.CreateContext();
        var loaded = await new RecipeRepository(read).GetByIdAsync(recipeId);

        loaded.Should().NotBeNull();
        loaded!.Title.Should().Be("Борщ");
        loaded.Ingredients.Should().HaveCount(2);
        loaded.Ingredients.OrderBy(i => i.Order).Select(i => i.Ingredient.Name).Should().Equal("Соль", "Вода");
        loaded.Ingredients.Select(i => i.Order).Should().Equal(0, 1);
        loaded.Categories.Should().ContainSingle().Which.Name.Should().Be("Супы");
        loaded.CreatedAt.Should().NotBe(default);
    }

    [Fact]
    public async Task Ingredient_normalized_name_is_unique_case_insensitively()
    {
        await using var write = Fixture.CreateContext();
        var repo = new IngredientRepository(write);
        await repo.AddAsync(Ingredient.Create("Помидор"));
        await write.SaveChangesAsync();

        await using var conflict = Fixture.CreateContext();
        await new IngredientRepository(conflict).AddAsync(Ingredient.Create("помидор"));

        var act = () => conflict.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Category_normalized_name_is_unique_case_insensitively()
    {
        await using var write = Fixture.CreateContext();
        var repo = new CategoryRepository(write);
        await repo.AddAsync(Category.Create("Десерты"));
        await write.SaveChangesAsync();

        await using var conflict = Fixture.CreateContext();
        await new CategoryRepository(conflict).AddAsync(Category.Create("десерты"));

        var act = () => conflict.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Deleting_recipe_removes_its_ingredient_rows_but_keeps_ingredient()
    {
        await using var write = Fixture.CreateContext();
        var ingredientRepo = new IngredientRepository(write);
        var recipeRepo = new RecipeRepository(write);

        var salt = Ingredient.Create("Соль");
        await ingredientRepo.AddAsync(salt);
        var recipe = Recipe.Create("Борщ", "Варить", 4, 10, 20);
        recipe.AddIngredient(salt, 5, Unit.Gram);
        await recipeRepo.AddAsync(recipe);
        await write.SaveChangesAsync();
        var recipeId = recipe.Id;

        await using var del = Fixture.CreateContext();
        var toDelete = await new RecipeRepository(del).GetByIdAsync(recipeId);
        new RecipeRepository(del).Remove(toDelete!);
        await del.SaveChangesAsync();

        await using var read = Fixture.CreateContext();
        var context = read;
        (await context.Recipes.CountAsync()).Should().Be(0);
        (await context.RecipeIngredients.CountAsync()).Should().Be(0);
        (await context.Ingredients.CountAsync()).Should().Be(1);
    }

    [Fact]
    public async Task Deleting_used_ingredient_is_blocked_by_restrict()
    {
        await using var write = Fixture.CreateContext();
        var ingredientRepo = new IngredientRepository(write);
        var recipeRepo = new RecipeRepository(write);

        var salt = Ingredient.Create("Соль");
        await ingredientRepo.AddAsync(salt);
        var recipe = Recipe.Create("Борщ", "Варить", 4, 10, 20);
        recipe.AddIngredient(salt, 5, Unit.Gram);
        await recipeRepo.AddAsync(recipe);
        await write.SaveChangesAsync();
        var ingredientId = salt.Id;

        await using var del = Fixture.CreateContext();
        var toDelete = await new IngredientRepository(del).GetByIdAsync(ingredientId);
        new IngredientRepository(del).Remove(toDelete!);

        var act = () => del.SaveChangesAsync();
        await act.Should().ThrowAsync<DbUpdateException>();
    }

    [Fact]
    public async Task Ingredient_repository_detects_usage()
    {
        await using var write = Fixture.CreateContext();
        var ingredientRepo = new IngredientRepository(write);
        var recipeRepo = new RecipeRepository(write);

        var used = Ingredient.Create("Соль");
        var unused = Ingredient.Create("Вода");
        await ingredientRepo.AddAsync(used);
        await ingredientRepo.AddAsync(unused);
        var recipe = Recipe.Create("Борщ", "Варить", 4, 10, 20);
        recipe.AddIngredient(used, 5, Unit.Gram);
        await recipeRepo.AddAsync(recipe);
        await write.SaveChangesAsync();

        var read = Fixture.CreateContext();
        (await new IngredientRepository(read).IsUsedAsync(used.Id)).Should().BeTrue();
        (await new IngredientRepository(read).IsUsedAsync(unused.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Category_repository_detects_usage()
    {
        await using var write = Fixture.CreateContext();
        var categoryRepo = new CategoryRepository(write);
        var recipeRepo = new RecipeRepository(write);

        var used = Category.Create("Супы");
        var unused = Category.Create("Десерты");
        await categoryRepo.AddAsync(used);
        await categoryRepo.AddAsync(unused);
        var recipe = Recipe.Create("Борщ", "Варить", 4, 10, 20);
        recipe.AddCategory(used);
        await recipeRepo.AddAsync(recipe);
        await write.SaveChangesAsync();

        var read = Fixture.CreateContext();
        (await new CategoryRepository(read).IsUsedAsync(used.Id)).Should().BeTrue();
        (await new CategoryRepository(read).IsUsedAsync(unused.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Ingredient_list_supports_case_insensitive_search()
    {
        await using var write = Fixture.CreateContext();
        var repo = new IngredientRepository(write);
        await repo.AddAsync(Ingredient.Create("Помидор"));
        await repo.AddAsync(Ingredient.Create("Огурец"));
        await write.SaveChangesAsync();

        var read = Fixture.CreateContext();
        var result = await new IngredientRepository(read).ListAsync("огур");

        result.Should().ContainSingle().Which.Name.Should().Be("Огурец");
    }
}
