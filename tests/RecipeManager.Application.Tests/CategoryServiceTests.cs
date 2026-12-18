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

public class CategoryServiceTests
{
    private readonly ICategoryRepository _repository = Substitute.For<ICategoryRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly CategoryService _service;

    public CategoryServiceTests()
    {
        _service = new CategoryService(_repository, _unitOfWork, new SaveCategoryRequestValidator());
    }

    [Fact]
    public async Task Create_AddsCategoryAndSaves()
    {
        var result = await _service.CreateAsync(new SaveCategoryRequest("Десерты"));

        result.Name.Should().Be("Десерты");
        await _repository.Received(1).AddAsync(Arg.Any<Category>(), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_ThrowsConflict_WhenNameExists()
    {
        _repository.GetByNormalizedNameAsync("десерты", Arg.Any<CancellationToken>())
            .Returns(Category.Create("Десерты"));

        var act = () => _service.CreateAsync(new SaveCategoryRequest("десерты"));

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Create_ThrowsValidation_WhenNameTooLong()
    {
        var act = () => _service.CreateAsync(new SaveCategoryRequest(new string('а', Category.NameMaxLength + 1)));

        await act.Should().ThrowAsync<ValidationException>();
    }

    [Fact]
    public async Task Get_ThrowsNotFound_WhenMissing()
    {
        _repository.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns((Category?)null);

        var act = () => _service.GetAsync(9);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Update_ThrowsNotFound_WhenMissing()
    {
        _repository.GetByIdAsync(9, Arg.Any<CancellationToken>()).Returns((Category?)null);

        var act = () => _service.UpdateAsync(9, new SaveCategoryRequest("Супы"));

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task Delete_ThrowsConflict_WhenCategoryIsUsed()
    {
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(Category.Create("Супы"));
        _repository.IsUsedAsync(1, Arg.Any<CancellationToken>()).Returns(true);

        var act = () => _service.DeleteAsync(1);

        await act.Should().ThrowAsync<ConflictException>();
    }

    [Fact]
    public async Task Delete_RemovesUnusedCategory()
    {
        var category = Category.Create("Супы");
        _repository.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(category);

        await _service.DeleteAsync(1);

        _repository.Received(1).Remove(category);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
