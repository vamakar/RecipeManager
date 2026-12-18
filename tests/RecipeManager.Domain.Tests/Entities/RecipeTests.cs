using FluentAssertions;
using RecipeManager.Domain.Common;
using RecipeManager.Domain.Entities;
using RecipeManager.Domain.Units;
using Xunit;

namespace RecipeManager.Domain.Tests.Entities;

public class RecipeTests
{
    private static readonly DateTimeOffset FixedCreatedAt = new(2026, 1, 15, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset FixedUpdatedAt = new(2026, 2, 20, 12, 30, 0, TimeSpan.Zero);

    private static Recipe CreateValidRecipe() =>
        Recipe.Create(
            title: "Борщ",
            instructions: "Нарезать овощи и варить 40 минут.",
            servings: 4,
            prepTimeMinutes: 20,
            cookTimeMinutes: 40,
            description: "Классический украинский суп",
            createdAt: FixedCreatedAt);

    [Fact]
    public void Create_SetsAllDetails()
    {
        var recipe = CreateValidRecipe();

        recipe.Title.Should().Be("Борщ");
        recipe.Description.Should().Be("Классический украинский суп");
        recipe.Instructions.Should().Be("Нарезать овощи и варить 40 минут.");
        recipe.Servings.Should().Be(4);
        recipe.PrepTimeMinutes.Should().Be(20);
        recipe.CookTimeMinutes.Should().Be(40);
        recipe.CreatedAt.Should().Be(FixedCreatedAt);
        recipe.UpdatedAt.Should().BeNull();
        recipe.Id.Should().Be(0);
    }

    [Fact]
    public void Create_TrimsTextFields()
    {
        var recipe = Recipe.Create("  Борщ  ", "  Варить  ", 2, 5, 10, "  Описание  ");

        recipe.Title.Should().Be("Борщ");
        recipe.Instructions.Should().Be("Варить");
        recipe.Description.Should().Be("Описание");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenTitleIsEmpty(string title)
    {
        var act = () => Recipe.Create(title, "Варить", 4, 10, 10);

        act.Should().Throw<DomainException>().WithMessage("*Название рецепта*");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenInstructionsAreEmpty(string instructions)
    {
        var act = () => Recipe.Create("Борщ", instructions, 4, 10, 10);

        act.Should().Throw<DomainException>().WithMessage("*Инструкция*");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_Throws_WhenServingsAreNotPositive(int servings)
    {
        var act = () => Recipe.Create("Борщ", "Варить", servings, 10, 10);

        act.Should().Throw<DomainException>().WithMessage("*порций*");
    }

    [Theory]
    [InlineData(-1, 0)]
    [InlineData(0, -5)]
    public void Create_Throws_WhenTimesAreNegative(int prepTime, int cookTime)
    {
        var act = () => Recipe.Create("Борщ", "Варить", 4, prepTime, cookTime);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Create_Throws_WhenTitleIsTooLong()
    {
        var act = () => Recipe.Create(new string('Б', Recipe.TitleMaxLength + 1), "Варить", 4, 10, 10);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void TotalTimeMinutes_IsSumOfPrepAndCook()
    {
        CreateValidRecipe().TotalTimeMinutes.Should().Be(60);
    }

    [Fact]
    public void UpdateDetails_ReplacesValuesAndSetsUpdatedAt()
    {
        var recipe = CreateValidRecipe();

        recipe.UpdateDetails("Щи", "Из капусты", "Варить 30 минут", 6, 15, 30, FixedUpdatedAt);

        recipe.Title.Should().Be("Щи");
        recipe.Description.Should().Be("Из капусты");
        recipe.Instructions.Should().Be("Варить 30 минут");
        recipe.Servings.Should().Be(6);
        recipe.TotalTimeMinutes.Should().Be(45);
        recipe.UpdatedAt.Should().Be(FixedUpdatedAt);
    }

    [Fact]
    public void UpdateDetails_Throws_AndKeepsPreviousValues_WhenInvalid()
    {
        var recipe = CreateValidRecipe();

        var act = () => recipe.UpdateDetails("", null, "Варить", 4, 10, 10, FixedUpdatedAt);

        act.Should().Throw<DomainException>();
        recipe.Title.Should().Be("Борщ");
        recipe.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void AddIngredient_AddsItemWithSequentialOrder()
    {
        var recipe = CreateValidRecipe();
        var salt = Ingredient.Create("Соль");
        var water = Ingredient.Create("Вода");

        var first = recipe.AddIngredient(salt, 5, Unit.Gram, updatedAt: FixedUpdatedAt);
        var second = recipe.AddIngredient(water, 1, Unit.Liter, updatedAt: FixedUpdatedAt);

        recipe.Ingredients.Should().HaveCount(2);
        first.Order.Should().Be(0);
        second.Order.Should().Be(1);
        first.Quantity.Should().Be(5);
        first.Unit.Should().Be(Unit.Gram);
        second.Unit.Should().Be(Unit.Liter);
        recipe.UpdatedAt.Should().Be(FixedUpdatedAt);
    }

    [Fact]
    public void AddIngredient_AllowsMissingQuantity_ForSeasonings()
    {
        var recipe = CreateValidRecipe();

        var item = recipe.AddIngredient(Ingredient.Create("Соль"), quantity: null, unit: Unit.None, note: "по вкусу");

        item.Quantity.Should().BeNull();
        item.Unit.Should().Be(Unit.None);
        item.Note.Should().Be("по вкусу");
    }

    [Fact]
    public void AddIngredient_Throws_WhenSameIngredientAddedTwice()
    {
        var recipe = CreateValidRecipe();
        recipe.AddIngredient(Ingredient.Create("Соль"), 5, Unit.Gram);

        var act = () => recipe.AddIngredient(Ingredient.Create(" соль "), 3, Unit.Gram);

        act.Should().Throw<DomainException>().WithMessage("*уже добавлен*");
        recipe.Ingredients.Should().HaveCount(1);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public void AddIngredient_Throws_WhenQuantityIsNotPositive(decimal quantity)
    {
        var recipe = CreateValidRecipe();

        var act = () => recipe.AddIngredient(Ingredient.Create("Соль"), quantity, Unit.Gram);

        act.Should().Throw<DomainException>().WithMessage("*Количество*");
    }

    [Fact]
    public void AddIngredient_Throws_WhenUnitGivenWithoutQuantity()
    {
        var recipe = CreateValidRecipe();

        var act = () => recipe.AddIngredient(Ingredient.Create("Соль"), quantity: null, unit: Unit.Gram);

        act.Should().Throw<DomainException>().WithMessage("*без количества*");
    }

    [Fact]
    public void AddIngredient_Throws_WhenNoteIsTooLong()
    {
        var recipe = CreateValidRecipe();
        var note = new string('н', RecipeIngredient.NoteMaxLength + 1);

        var act = () => recipe.AddIngredient(Ingredient.Create("Соль"), 1, Unit.Gram, note);

        act.Should().Throw<DomainException>().WithMessage("*Примечание*");
    }

    [Fact]
    public void RemoveIngredient_RemovesItemAndReindexesTheRest()
    {
        var recipe = CreateValidRecipe();
        var salt = Ingredient.Create("Соль");
        var water = Ingredient.Create("Вода");
        var beet = Ingredient.Create("Свёкла");
        recipe.AddIngredient(salt, 5, Unit.Gram);
        recipe.AddIngredient(water, 1, Unit.Liter);
        recipe.AddIngredient(beet, 2, Unit.Piece);

        recipe.RemoveIngredient(water, FixedUpdatedAt);

        recipe.Ingredients.Should().HaveCount(2);
        recipe.Ingredients.Select(item => item.Order).Should().Equal(0, 1);
        recipe.Ingredients.Select(item => item.Ingredient.Name).Should().Equal("Соль", "Свёкла");
    }

    [Fact]
    public void RemoveIngredient_Throws_WhenIngredientIsNotInRecipe()
    {
        var recipe = CreateValidRecipe();

        var act = () => recipe.RemoveIngredient(Ingredient.Create("Перец"));

        act.Should().Throw<DomainException>().WithMessage("*отсутствует*");
    }

    [Fact]
    public void SetIngredientAmount_UpdatesQuantityAndUnit()
    {
        var recipe = CreateValidRecipe();
        var salt = Ingredient.Create("Соль");
        recipe.AddIngredient(salt, 5, Unit.Gram);

        recipe.SetIngredientAmount(salt, 2, Unit.Teaspoon, "мелкая");

        var item = recipe.Ingredients.Single();
        item.Quantity.Should().Be(2);
        item.Unit.Should().Be(Unit.Teaspoon);
        item.Note.Should().Be("мелкая");
    }

    [Fact]
    public void ReorderIngredients_AppliesNewOrder()
    {
        var recipe = CreateValidRecipe();
        var salt = Ingredient.Create("Соль");
        var water = Ingredient.Create("Вода");
        recipe.AddIngredient(salt, 5, Unit.Gram);
        recipe.AddIngredient(water, 1, Unit.Liter);

        recipe.ReorderIngredients([water, salt]);

        recipe.Ingredients.Select(item => item.Ingredient.Name).Should().Equal("Вода", "Соль");
        recipe.Ingredients.Select(item => item.Order).Should().Equal(0, 1);
    }

    [Fact]
    public void ReorderIngredients_Throws_WhenListIsIncomplete()
    {
        var recipe = CreateValidRecipe();
        var salt = Ingredient.Create("Соль");
        recipe.AddIngredient(salt, 5, Unit.Gram);
        recipe.AddIngredient(Ingredient.Create("Вода"), 1, Unit.Liter);

        var act = () => recipe.ReorderIngredients([salt]);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void AddCategory_AddsCategoryOnce()
    {
        var recipe = CreateValidRecipe();
        var soups = Category.Create("Супы");

        recipe.AddCategory(soups, FixedUpdatedAt);

        recipe.Categories.Should().ContainSingle().Which.Name.Should().Be("Супы");
        recipe.UpdatedAt.Should().Be(FixedUpdatedAt);
    }

    [Fact]
    public void AddCategory_Throws_WhenCategoryAlreadyAssigned()
    {
        var recipe = CreateValidRecipe();
        recipe.AddCategory(Category.Create("Супы"));

        var act = () => recipe.AddCategory(Category.Create("супы"));

        act.Should().Throw<DomainException>().WithMessage("*уже указана*");
    }

    [Fact]
    public void RemoveCategory_RemovesAssignedCategory()
    {
        var recipe = CreateValidRecipe();
        var category = Category.Create("Супы");
        recipe.AddCategory(category);

        recipe.RemoveCategory(category);

        recipe.Categories.Should().BeEmpty();
    }

    [Fact]
    public void RemoveCategory_Throws_WhenCategoryIsNotAssigned()
    {
        var recipe = CreateValidRecipe();

        var act = () => recipe.RemoveCategory(Category.Create("Десерты"));

        act.Should().Throw<DomainException>().WithMessage("*отсутствует*");
    }
}
