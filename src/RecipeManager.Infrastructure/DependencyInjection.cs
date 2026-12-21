using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using RecipeManager.Application.Abstractions;
using RecipeManager.Infrastructure.Data;
using RecipeManager.Infrastructure.Repositories;

namespace RecipeManager.Infrastructure;

public static class DependencyInjection
{
    /// <summary>Регистрирует DbContext, репозитории и UnitOfWork. Строка подключения — ConnectionStrings:RecipeManager.</summary>
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var connectionString = configuration.GetConnectionString("RecipeManager")
            ?? throw new InvalidOperationException("Не задана строка подключения ConnectionStrings:RecipeManager.");

        services.AddDbContext<RecipeDbContext>(options => options.UseNpgsql(connectionString));

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IRecipeRepository, RecipeRepository>();
        services.AddScoped<IIngredientRepository, IngredientRepository>();
        services.AddScoped<ICategoryRepository, CategoryRepository>();

        return services;
    }
}
