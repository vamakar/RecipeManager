using FluentValidation;
using RecipeManager.Application.Abstractions;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Mapping;
using RecipeManager.Domain.Common;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Services;

public sealed class IngredientService(
    IIngredientRepository ingredients,
    IUnitOfWork unitOfWork,
    IValidator<SaveIngredientRequest> validator) : IIngredientService
{
    public async Task<IngredientDto> GetAsync(int id, CancellationToken cancellationToken = default)
    {
        var ingredient = await ingredients.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), id);
        return ingredient.ToDto();
    }

    public async Task<IReadOnlyList<IngredientDto>> ListAsync(string? search, CancellationToken cancellationToken = default)
    {
        var list = await ingredients.ListAsync(search, cancellationToken);
        return list.Select(i => i.ToDto()).ToList();
    }

    public async Task<IngredientDto> CreateAsync(SaveIngredientRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var ingredient = Ingredient.Create(request.Name);
        await EnsureNameIsFreeAsync(ingredient.NormalizedName, null, cancellationToken);

        await ingredients.AddAsync(ingredient, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ingredient.ToDto();
    }

    public async Task<IngredientDto> UpdateAsync(int id, SaveIngredientRequest request, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(request, cancellationToken);

        var ingredient = await ingredients.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), id);

        ingredient.Rename(request.Name);
        await EnsureNameIsFreeAsync(ingredient.NormalizedName, id, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
        return ingredient.ToDto();
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var ingredient = await ingredients.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Ingredient), id);

        if (await ingredients.IsUsedAsync(id, cancellationToken))
        {
            throw new ConflictException($"Ингредиент «{ingredient.Name}» используется в рецептах и не может быть удалён.");
        }

        ingredients.Remove(ingredient);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task EnsureNameIsFreeAsync(string normalizedName, int? ownId, CancellationToken cancellationToken)
    {
        var existing = await ingredients.GetByNormalizedNameAsync(normalizedName, cancellationToken);
        if (existing is not null && existing.Id != ownId)
        {
            throw new ConflictException($"Ингредиент «{existing.Name}» уже существует.");
        }
    }
}
