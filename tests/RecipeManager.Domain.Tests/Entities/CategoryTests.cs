using FluentAssertions;
using RecipeManager.Domain.Common;
using RecipeManager.Domain.Entities;
using Xunit;

namespace RecipeManager.Domain.Tests.Entities;

public class CategoryTests
{
    [Fact]
    public void Create_TrimsNameAndNormalizesIt()
    {
        var category = Category.Create("  Десерты  ");

        category.Name.Should().Be("Десерты");
        category.NormalizedName.Should().Be("десерты");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_Throws_WhenNameIsEmpty(string name)
    {
        var act = () => Category.Create(name);

        act.Should().Throw<DomainException>().WithMessage("*Название категории*");
    }

    [Fact]
    public void Create_Throws_WhenNameIsTooLong()
    {
        var name = new string('я', Category.NameMaxLength + 1);

        var act = () => Category.Create(name);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Rename_UpdatesName()
    {
        var category = Category.Create("Супы");

        category.Rename("Горячие супы");

        category.Name.Should().Be("Горячие супы");
        category.NormalizedName.Should().Be("горячие супы");
    }
}
