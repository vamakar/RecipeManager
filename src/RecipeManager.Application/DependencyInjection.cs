using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using RecipeManager.Application.Services;

namespace RecipeManager.Application;

public static class DependencyInjection
{
    /// <summary>Регистрирует сервисы и валидаторы слоя Application.</summary>
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddSingleton(TimeProvider.System);

        services.AddValidatorsFromAssemblyContaining<IRecipeService>(ServiceLifetime.Singleton);

        services.AddScoped<IRecipeService, RecipeService>();
        services.AddScoped<IIngredientService, IngredientService>();
        services.AddScoped<ICategoryService, CategoryService>();

        return services;
    }
}
