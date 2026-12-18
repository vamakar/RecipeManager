using FluentValidation;
using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Entities;

namespace RecipeManager.Application.Validation;

public sealed class SaveIngredientRequestValidator : AbstractValidator<SaveIngredientRequest>
{
    public SaveIngredientRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название ингредиента обязательно.")
            .MaximumLength(Ingredient.NameMaxLength)
            .WithMessage($"Название ингредиента не длиннее {Ingredient.NameMaxLength} символов.");
    }
}

public sealed class SaveCategoryRequestValidator : AbstractValidator<SaveCategoryRequest>
{
    public SaveCategoryRequestValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Название категории обязательно.")
            .MaximumLength(Category.NameMaxLength)
            .WithMessage($"Название категории не длиннее {Category.NameMaxLength} символов.");
    }
}

public sealed class RecipeIngredientInputValidator : AbstractValidator<RecipeIngredientInput>
{
    public RecipeIngredientInputValidator()
    {
        RuleFor(x => x.IngredientId).GreaterThan(0).WithMessage("Укажите идентификатор ингредиента.");
        RuleFor(x => x.Quantity)
            .GreaterThan(0m).When(x => x.Quantity.HasValue)
            .WithMessage("Количество должно быть больше нуля.");
        RuleFor(x => x.Unit)
            .IsInEnum().WithMessage("Неизвестная единица измерения.");
        RuleFor(x => x.Unit)
            .Equal(RecipeManager.Domain.Units.Unit.None)
            .When(x => !x.Quantity.HasValue)
            .WithMessage("Единица измерения указана без количества.");
        RuleFor(x => x.Note)
            .MaximumLength(RecipeIngredient.NoteMaxLength)
            .WithMessage($"Примечание не длиннее {RecipeIngredient.NoteMaxLength} символов.");
    }
}

public sealed class SaveRecipeRequestValidator : AbstractValidator<SaveRecipeRequest>
{
    public SaveRecipeRequestValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Название рецепта обязательно.")
            .MaximumLength(Recipe.TitleMaxLength)
            .WithMessage($"Название рецепта не длиннее {Recipe.TitleMaxLength} символов.");
        RuleFor(x => x.Description)
            .MaximumLength(Recipe.DescriptionMaxLength)
            .WithMessage($"Описание не длиннее {Recipe.DescriptionMaxLength} символов.");
        RuleFor(x => x.Instructions)
            .NotEmpty().WithMessage("Инструкция обязательна.")
            .MaximumLength(Recipe.InstructionsMaxLength)
            .WithMessage($"Инструкция не длиннее {Recipe.InstructionsMaxLength} символов.");
        RuleFor(x => x.Servings).GreaterThan(0).WithMessage("Количество порций должно быть больше нуля.");
        RuleFor(x => x.PrepTimeMinutes).GreaterThanOrEqualTo(0).WithMessage("Время подготовки не может быть отрицательным.");
        RuleFor(x => x.CookTimeMinutes).GreaterThanOrEqualTo(0).WithMessage("Время приготовления не может быть отрицательным.");

        RuleForEach(x => x.Ingredients).SetValidator(new RecipeIngredientInputValidator());
        RuleFor(x => x.Ingredients)
            .Must(items => items.Select(i => i.IngredientId).Distinct().Count() == items.Count)
            .WithMessage("Один ингредиент нельзя указать в рецепте дважды.");

        RuleFor(x => x.CategoryIds)
            .Must(ids => ids.Distinct().Count() == ids.Count)
            .WithMessage("Категории в списке не должны повторяться.");
    }
}

public sealed class RecipeFilterValidator : AbstractValidator<RecipeFilter>
{
    public RecipeFilterValidator()
    {
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1).WithMessage("Номер страницы начинается с 1.");
        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, RecipeFilter.MaxPageSize)
            .WithMessage($"Размер страницы от 1 до {RecipeFilter.MaxPageSize}.");
        RuleFor(x => x.MaxTotalTimeMinutes)
            .GreaterThanOrEqualTo(0).When(x => x.MaxTotalTimeMinutes.HasValue)
            .WithMessage("Максимальное время не может быть отрицательным.");
    }
}
