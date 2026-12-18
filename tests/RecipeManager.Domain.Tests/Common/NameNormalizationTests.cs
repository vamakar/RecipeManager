using FluentAssertions;
using RecipeManager.Domain.Common;
using RecipeManager.Domain.Entities;
using Xunit;

namespace RecipeManager.Domain.Tests.Common;

public class NameNormalizationTests
{
    [Theory]
    [InlineData("Помидор", "помидор")]
    [InlineData("  Помидор  ", "помидор")]
    [InlineData("Соль   морская", "соль морская")]
    [InlineData("СОЛЬ\tМОРСКАЯ", "соль морская")]
    public void Normalize_LowercasesAndCollapsesWhitespace(string input, string expected)
    {
        NameNormalization.Normalize(input).Should().Be(expected);
    }

    [Fact]
    public void Normalize_ReturnsEmpty_WhenInputIsBlank()
    {
        NameNormalization.Normalize("   ").Should().BeEmpty();
    }

    [Fact]
    public void Normalize_MakesDifferentSpellingsEqual()
    {
        var first = NameNormalization.Normalize("Помидор");
        var second = NameNormalization.Normalize(" помидор ");

        first.Should().Be(second);
    }
}
