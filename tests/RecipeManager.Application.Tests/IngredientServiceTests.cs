using FluentAssertions;
using FluentValidation;
using NSubstitute;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Services;
using RecipeManager.Application.Validation;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Tests;

public class IngredientServiceTests
{
    private readonly IIngredientRepository _repository = Substitute.For<IIngredientRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IngredientService _service;

    public IngredientServiceTests()
    {
        _service = new IngredientService(_repository, _unitOfWork, new SaveIngredientRequestValidator());
    }

    [Fact]
    public async Task Create_AddsIngredientAndSaves()
    {
        var result = await _service.CreateAsync(new SaveIngredientRequest("  Помидор "));

        result.Name.Should().Be("Помидор");
        await _repository.Received(1).AddAsync(Arg.Is<Ingredient>(i => i.NormalizedName == "помидор"), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsConflict_WhenNameExistsInAnyCase()
    {
        _repository.GetByNormalizedNameAsync("помидор", Arg.Any<CancellationToken>())
            .Returns(Ingredient.Create("Помидор"));

        var act = () => _service.CreateAsync(new SaveIngredientRequest("ПОМИДОР"));

        await act.Should().ThrowAsync<ConflictException>();
        await _unitOfWork.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsValidation_WhenNameIsEmpty()
    {
        var act = () => _service.CreateAsync(new SaveIngredientRequest(" "));

        await act.Should().ThrowAsync<ValidationException>();
        await _repository.DidNotReceiveWithAnyArgs().AddAsync(default!, default);
    }

    [Fact]
    public async Task Get_ThrowsNotFound_WhenMissing()
    {
        _repository.GetByIdAsync(5, Arg.Any<CancellationToken>()).Returns((Ingredient?)null);

        var act = () => _service.GetAsync(5);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Update_RenamesIngredient()
    {
        var ingredient = Ingredient.Create("Сахар");
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(ingredient);

        var result = await _service.UpdateAsync(1, new SaveIngredientRequest("Сахар коричневый"));

        result.Name.Should().Be("Сахар коричневый");
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Update_AllowsKeepingOwnName_WithDifferentCase()
    {
        // Id у новой сущности 0, поэтому «чужой» объект с тем же Id 0 считается этой же записью.
        var ingredient = Ingredient.Create("Сахар");
        _repository.GetByIdAsync(0, Arg.Any<CancellationToken>()).Returns(ingredient);
        _repository.GetByNormalizedNameAsync("сахар", Arg.Any<CancellationToken>()).Returns(ingredient);

        var result = await _service.UpdateAsync(0, new SaveIngredientRequest("САХАР"));

        result.Name.Should().Be("САХАР");
    }

    [Fact]
    public async Task Delete_ThrowsConflict_WhenIngredientIsUsed()
    {
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Ingredient.Create("Соль"));
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var act = () => _service.DeleteAsync(1);

        await act.Should().ThrowAsync<ConflictException>();
        _repository.DidNotReceiveWithAnyArgs().Remove(default!);
    }

    [Fact]
    public async Task Delete_RemovesUnusedIngredient()
    {
        var ingredient = Ingredient.Create("Соль");
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(ingredient);
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(false);

        await _service.DeleteAsync(1);

        _repository.Received(1).Remove(ingredient);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task List_MapsToDtos()
    {
        _repository.ListAsync("со", Arg.Any<CancellationToken>())
            .Returns([Ingredient.Create("Соль"), Ingredient.Create("Сода")]);

        var result = await _service.ListAsync("со");

        result.Select(i => i.Name).Should().Equal("Соль", "Сода");
    }
}
