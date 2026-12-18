using FluentAssertions;
using RecipeManager.Domain.Common;
using RecipeManager.Domain.Entities;
using Xunit;

namespace RecipeManager.Domain.Tests.Entities;

public class IngredientTests
{
    [Fact]
    public void Create_TrimsName()
    {
        var ingredient = Ingredient.Create("  Помидор  ");

        ingredient.Name.Should().Be("Помидор");
    }

    [Fact]
    public void Create_ComputesNormalizedName_IgnoringCaseAndSpaces()
    {
        var ingredient = Ingredient.Create("  Соль   Морская ");

        ingredient.NormalizedName.Should().Be("соль морская");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData(null)]
    public void Create_Throws_WhenNameIsEmpty(string? name)
    {
        var act = () => Ingredient.Create(name!);

        act.Should().Throw<DomainException>().WithMessage("*Название ингредиента*");
    }

    [Fact]
    public void Create_Throws_WhenNameIsTooLong()
    {
        var name = new string('а', Ingredient.NameMaxLength + 1);

        var act = () => Ingredient.Create(name);

        act.Should().Throw<DomainException>().WithMessage("*длина*");
    }

    [Fact]
    public void Rename_UpdatesNameAndNormalizedName()
    {
        var ingredient = Ingredient.Create("Сахар");

        ingredient.Rename("  Сахар коричневый ");

        ingredient.Name.Should().Be("Сахар коричневый");
        ingredient.NormalizedName.Should().Be("сахар коричневый");
    }

    [Fact]
    public void Rename_Throws_WhenNameIsEmpty()
    {
        var ingredient = Ingredient.Create("Сахар");

        var act = () => ingredient.Rename("  ");

        act.Should().Throw<DomainException>();
        ingredient.Name.Should().Be("Сахар");
    }
}
