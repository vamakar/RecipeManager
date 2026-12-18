using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Services;
using RecipeManager.Application.Validation;
using RecipeManager.Domain.Entities;
using RecipeManager.Domain.Units;

namespace RecipeManager.Application.Tests;

public class RecipeServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 10, 9, 0, 0, TimeSpan.Zero);

    private readonly IRecipeRepository _recipes = Substitute.For<IRecipeRepository>();
    private readonly IIngredientRepository _ingredients = Substitute.For<IIngredientRepository>();
    private readonly ICategoryRepository _categories = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly RecipeService _service;

    private readonly Ingredient _salt = TestData.Ingredient(1, "Соль");
    private readonly Ingredient _water = TestData.Ingredient(2, "Вода");
    private readonly Category _soups = TestData.Category(10, "Супы");
    private readonly Category _hot = TestData.Category(11, "Горячее");

    public RecipeServiceTests()
    {
        _service = new RecipeService(
            _recipes,
            _ingredients,
            _categories,
            _unitOfWork,
            new SaveRecipeRequestValidator(),
            new RecipeFilterValidator(),
            new FakeTimeProvider(Now));

        _ingredients.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => new[] { _salt, _water }.Where(i => call.Arg<IReadOnlyCollection<int>>().Contains(i.Id)).ToList());
        _categories.GetByIdsAsync(Arg.Any<IReadOnlyCollection<int>>(), Arg.Any<CancellationToken>())
            .Returns(call => new[] { _soups, _hot }.Where(c => call.Arg<IReadOnlyCollection<int>>().Contains(c.Id)).ToList());
    }

    private static SaveRecipeRequest ValidRequest() => new()
    {
        Title = "Борщ",
        Description = "Суп",
        Instructions = "Варить",
        Servings = 4,
        PrepTimeMinutes = 20,
        CookTimeMinutes = 40,
        Ingredients =
        [
            new RecipeIngredientInput { IngredientId = 1, Quantity = 5, Unit = Unit.Gram },
            new RecipeIngredientInput { IngredientId = 2, Quantity = 1, Unit = Unit.Liter },
        ],
        CategoryIds = [10],
    };

    // ---------- Create ----------

    [Fact]
    public async Task Create_BuildsRecipeWithIngredientsAndCategories_AndSaves()
    {
        var result = await _service.CreateAsync(ValidRequest());

        result.Title.Should().Be("Борщ");
        result.TotalTimeMinutes.Should().Be(60);
        result.CreatedAt.Should().Be(Now);
        result.UpdatedAt.Should().Be(Now);
        result.Ingredients.Select(i => i.IngredientName).Should().Equal("Соль", "Вода");
        result.Categories.Select(c => c.Name).Should().Equal("Супы");
        await _recipes.Received(1).AddAsync(Arg.Any<Recipe>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsNotFound_WhenIngredientDoesNotExist()
    {
        var request = ValidRequest() with
        {
            Ingredients = [new RecipeIngredientInput { IngredientId = 99, Quantity = 1, Unit = Unit.Piece }],
        };

        var act = () => _service.CreateAsync(request);

        await act.Should().ThrowAsync<NotFoundException>().WithMessage("*99*");
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsNotFound_WhenCategoryDoesNotExist()
    {
        var request = ValidRequest() with { CategoryIds = [10, 77] };

        var act = () => _service.CreateAsync(request);

        await act.Should().ThrowAsync<NotFoundException>().WithMessage("*77*");
    }

    [Fact]
    public async Task Create_ThrowsValidation_WhenServingsIsZero()
    {
        var act = () => _service.CreateAsync(ValidRequest() with { Servings = 0 });

        await act.Should().ThrowAsync<ValidationException>();
        await _recipes.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Create_ThrowsValidation_WhenIngredientRepeated()
    {
        var request = ValidRequest() with
        {
            Ingredients =
            [
                new RecipeIngredientInput { IngredientId = 1, Quantity = 1, Unit = Unit.Gram },
                new RecipeIngredientInput { IngredientId = 1, Quantity = 2, Unit = Unit.Gram },
            ],
        };

        var act = () => _service.CreateAsync(request);

        await act.Should().ThrowAsync<ValidationException>().WithMessage("*дважды*");
    }

    [Fact]
    public async Task Create_ThrowsValidation_WhenUnitWithoutQuantity()
    {
        var request = ValidRequest() with
        {
            Ingredients = [new RecipeIngredientInput { IngredientId = 1, Quantity = null, Unit = Unit.Gram }],
        };

        var act = () => _service.CreateAsync(request);

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Create_AllowsRecipeWithoutIngredientsAndCategories()
    {
        var result = await _service.CreateAsync(ValidRequest() with { Ingredients = [], CategoryIds = [] });

        result.Ingredients.Should().BeEmpty();
        result.Categories.Should().BeEmpty();
    }

    // ---------- Get / Delete ----------

    [Fact]
    public async Task Get_ReturnsMappedRecipe()
    {
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(TestData.Recipe(5, "Щи"));

        var result = await _service.GetAsync(5);

        result.Id.Should().Be(5);
        result.Title.Should().Be("Щи");
    }

    [Fact]
    public async Task Get_ThrowsNotFound_WhenMissing()
    {
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns((Recipe?)null);

        var act = () => _service.GetAsync(5);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Delete_RemovesRecipeAndSaves()
    {
        var recipe = TestData.Recipe(5);
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(recipe);

        await _service.DeleteAsync(5);

        _recipes.Received(1).Remove(recipe);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Delete_ThrowsNotFound_WhenMissing()
    {
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns((Recipe?)null);

        var act = () => _service.DeleteAsync(5);

        await act.Should().ThrowAsync<NotFoundException>();
        _recipes.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    // ---------- Update ----------

    [Fact]
    public async Task Update_ThrowsNotFound_WhenRecipeMissing()
    {
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns((Recipe?)null);

        var act = () => _service.UpdateAsync(5, ValidRequest());

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Update_ReplacesDetails_AndSetsUpdatedAt()
    {
        var recipe = TestData.Recipe(5);
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(recipe);

        var result = await _service.UpdateAsync(5, ValidRequest() with { Title = "Щи", Servings = 6 });

        result.Title.Should().Be("Щи");
        result.Servings.Should().Be(6);
        result.UpdatedAt.Should().Be(Now);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_SynchronizesIngredients_AddRemoveChangeAndReorder()
    {
        var recipe = TestData.Recipe(5);
        recipe.AddIngredient(_salt, 5, Unit.Gram);
        var pepper = TestData.Ingredient(3, "Перец");
        recipe.AddIngredient(pepper, 1, Unit.Pinch);
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(recipe);

        // Перец убираем, воду добавляем первой, у соли меняем количество.
        var request = ValidRequest() with
        {
            Ingredients =
            [
                new RecipeIngredientInput { IngredientId = 2, Quantity = 2, Unit = Unit.Liter },
                new RecipeIngredientInput { IngredientId = 1, Quantity = 10, Unit = Unit.Gram, Note = "крупная" },
            ],
        };

        var result = await _service.UpdateAsync(5, request);

        result.Ingredients.Select(i => i.IngredientName).Should().Equal("Вода", "Соль");
        result.Ingredients.Select(i => i.Order).Should().Equal(0, 1);
        result.Ingredients[1].Quantity.Should().Be(10);
        result.Ingredients[1].Note.Should().Be("крупная");
    }

    [Fact]
    public async Task Update_SynchronizesCategories()
    {
        var recipe = TestData.Recipe(5);
        recipe.AddCategory(_soups);
        _recipes.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns(recipe);

        var result = await _service.UpdateAsync(5, ValidRequest() with { CategoryIds = [11] });

        result.Categories.Select(c => c.Name).Should().Equal("Горячее");
    }

    // ---------- Search ----------

    [Fact]
    public async Task Search_MapsPageToSummaries()
    {
        var filter = new RecipeFilter { Search = "борщ", Page = 2, PageSize = 5 };
        _recipes.SearchAsync(filter, Arg.Any<CancellationToken>())
            .Returns(new PagedResult<Recipe>([TestData.Recipe(1)], 11, 2, 5));

        var result = await _service.SearchAsync(filter);

        result.TotalCount.Should().Be(11);
        result.TotalPages.Should().Be(3);
        result.Items.Should().ContainSingle().Which.Title.Should().Be("Борщ");
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public async Task Search_ThrowsValidation_ForInvalidPaging(int page, int pageSize)
    {
        var act = () => _service.SearchAsync(new RecipeFilter { Page = page, PageSize = pageSize });

        await act.Should().ThrowAsync<ValidationException>();
        await _recipes.DidNotReceiveWithAnyArgs().SearchAsync(default!, default);
    }
}
