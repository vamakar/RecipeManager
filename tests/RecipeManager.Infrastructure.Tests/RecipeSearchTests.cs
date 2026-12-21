using FluentAssertions;
using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Entities;
using RecipeManager.Domain.Units;
using RecipeManager.Infrastructure.Repositories;

namespace RecipeManager.Infrastructure.Tests;

[Collection(PostgresCollection.Name)]
public sealed class RecipeSearchTests(PostgresFixture fixture) : DatabaseTestBase(fixture)
{
    private async Task SeedAsync()
    {
        await using var db = Fixture.CreateContext();
        var ingredients = new IngredientRepository(db);
        var categories = new CategoryRepository(db);
        var recipes = new RecipeRepository(db);

        var salt = Ingredient.Create("Соль");
        var water = Ingredient.Create("Вода");
        var beet = Ingredient.Create("Свёкла");
        await ingredients.AddAsync(salt);
        await ingredients.AddAsync(water);
        await ingredients.AddAsync(beet);

        var soups = Category.Create("Супы");
        var desserts = Category.Create("Десерты");
        await categories.AddAsync(soups);
        await categories.AddAsync(desserts);
        await db.SaveChangesAsync();

        var borsch = Recipe.Create("Борщ", "Варить", 4, 20, 40, createdAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero));
        borsch.AddIngredient(salt, 5, Unit.Gram);
        borsch.AddIngredient(water, 1, Unit.Liter);
        borsch.AddIngredient(beet, 2, Unit.Piece);
        borsch.AddCategory(soups);
        await recipes.AddAsync(borsch);

        var compote = Recipe.Create("Компот", "Варить фрукты", 6, 10, 20, createdAt: new DateTimeOffset(2026, 2, 1, 0, 0, 0, TimeSpan.Zero));
        compote.AddIngredient(water, 2, Unit.Liter);
        compote.AddCategory(desserts);
        await recipes.AddAsync(compote);

        await db.SaveChangesAsync();
    }

    [Fact]
    public async Task Search_filters_by_title_case_insensitively()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        var result = await new RecipeRepository(db).SearchAsync(new RecipeFilter { Search = "борщ" });

        result.TotalCount.Should().Be(1);
        result.Items.Should().ContainSingle().Which.Title.Should().Be("Борщ");
    }

    [Fact]
    public async Task Search_filters_by_category()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        var category = await new CategoryRepository(db).GetByNormalizedNameAsync("десерты");
        var result = await new RecipeRepository(db).SearchAsync(new RecipeFilter { CategoryId = category!.Id });

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Компот");
    }

    [Fact]
    public async Task Search_filters_by_ingredient()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        var beet = await new IngredientRepository(db).GetByNormalizedNameAsync("свёкла");
        var result = await new RecipeRepository(db).SearchAsync(new RecipeFilter { IngredientId = beet!.Id });

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Борщ");
    }

    [Fact]
    public async Task Search_filters_by_max_total_time()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        // Борщ — 60 минут, компот — 30. Фильтр до 30 оставит только компот.
        var result = await new RecipeRepository(db).SearchAsync(new RecipeFilter { MaxTotalTimeMinutes = 30 });

        result.Items.Should().ContainSingle().Which.Title.Should().Be("Компот");
    }

    [Fact]
    public async Task Search_paginates_results()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        var page1 = await new RecipeRepository(db).SearchAsync(new RecipeFilter { Page = 1, PageSize = 1 });
        var page2 = await new RecipeRepository(db).SearchAsync(new RecipeFilter { Page = 2, PageSize = 1 });

        page1.TotalCount.Should().Be(2);
        page1.Items.Should().HaveCount(1);
        page2.Items.Should().HaveCount(1);
        // Сортировка по CreatedAt убыванию: сначала компот (февраль), потом борщ (январь).
        page1.Items[0].Title.Should().Be("Компот");
        page2.Items[0].Title.Should().Be("Борщ");
    }

    [Fact]
    public async Task Search_returns_empty_page_for_missing_match()
    {
        await SeedAsync();

        await using var db = Fixture.CreateContext();
        var result = await new RecipeRepository(db).SearchAsync(new RecipeFilter { Search = "пицца" });

        result.TotalCount.Should().Be(0);
        result.Items.Should().BeEmpty();
    }
}
