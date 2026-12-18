using FluentValidation;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Mapping;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Services;

public sealed class CategoryService(
    ICategoryRepository categories,
    IUnitOfWork unitOfWork,
    IValidator<SaveCategoryRequest> validator) : ICategoryService
{
    public async Task<CategoryDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);
        return category.ToDto();
    }

    public async Task<IReadOnlyList<CategoryDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        var list = await categories.ListAsync(cancellationToken);
        return list.Select(c => c.ToDto()).ToList();
    }

    public async Task<CategoryDto> CreateAsync(SaveCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var category = Category.Create(request.Name);
        await EnsureNameIsFreeAsync(category.NormalizedName, null, cancellationToken);

        await categories.AddAsync(category, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return category.ToDto();
    }

    public async Task<CategoryDto> UpdateAsync(int id, SaveCategoryRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var category = await categories.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        category.Rename(request.Name);
        await EnsureNameIsFreeAsync(category.NormalizedName, id, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return category.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var category = await categories.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Category), id);

        if (await categories.IsUsedAsync(id, cancellationToken))
        {
            throw new ConflictException($"Категория «{category.Name}» используется в рецептах и не может быть удалена.");
        }

        categories.Remove(category);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureNameIsFreeAsync(string normalizedName, int? ownId, CancellationToken cancellationToken)
    {
        var existing = await categories.GetByNormalizedNameAsync(normalizedName, cancellationToken);
        if (existing is not null && existing.Id != ownId)
        {
            throw new ConflictException($"Категория «{existing.Name}» уже существует.");
        }
    }
}
