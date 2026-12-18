using FluentAssertions;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Services;
using RecipeManager.Application.Validation;
using RecipeManager.Domain.Units;

namespace RecipeManager.Application.Tests;

public class ValidatorsAndDiTests
{
    [Fact]
    public void RecipeIngredientInput_Rejects_NegativeQuantity()
    {
        var result = new RecipeIngredientInputValidator()
            .Validate(new RecipeIngredientInput { IngredientId = 1, Quantity = -1, Unit = Unit.Gram });

        result.IsValid.Should().BeFalse();
    }

    [Fact]
    public void RecipeIngredientInput_Accepts_TasteWithoutQuantity()
    {
        var result = new RecipeIngredientInputValidator()
            .Validate(new RecipeIngredientInput { IngredientId = 1, Quantity = null, Unit = Unit.None, Note = "по вкусу" });

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void SaveRecipe_Rejects_DuplicateCategories()
    {
        var request = new SaveRecipeRequest
        {
            Title = "Борщ",
            Instructions = "Варить",
            Servings = 2,
            CategoryIds = [1, 1],
        };

        new SaveRecipeRequestValidator().Validate(request).IsValid.Should().BeFalse();
    }

    [Fact]
    public void AddApplication_ResolvesAllServices()
    {
        var services = new ServiceCollection();
        services.AddApplication();
        services.AddScoped(_ => Substitute.For<IRecipeRepository>());
        services.AddScoped(_ => Substitute.For<IIngredientRepository>());
        services.AddScoped(_ => Substitute.For<ICategoryRepository>());
        services.AddScoped(_ => Substitute.For<IUnitOfWork>());

        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IRecipeService>().Should().BeOfType<RecipeService>();
        scope.ServiceProvider.GetRequiredService<IIngredientService>().Should().BeOfType<IngredientService>();
        scope.ServiceProvider.GetRequiredService<ICategoryService>().Should().BeOfType<CategoryService>();
        scope.ServiceProvider.GetRequiredService<IValidator<SaveRecipeRequest>>().Should().NotBeNull();
    }
}
