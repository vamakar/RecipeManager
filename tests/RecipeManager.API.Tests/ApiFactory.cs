using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using NSubstitute;
using RecipeManager.Application.Services;

namespace RecipeManager.API.Tests;

/// <summary>
/// Тестовая фабрика: подменяет сервисы Application моками, чтобы тестировать
/// HTTP-слой (маршруты, коды, ProblemDetails, сериализацию) без базы данных.
/// </summary>
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    public IRecipeService RecipeService { get; } = Substitute.For<IRecipeService>();

    public IIngredientService IngredientService { get; } = Substitute.For<IIngredientService>();

    public ICategoryService CategoryService { get; } = Substitute.For<ICategoryService>();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // В песочнице запись в журнал Windows (EventLog) недоступна; отключаем провайдеры логирования.
        builder.ConfigureLogging(logging => logging.ClearProviders());

        builder.ConfigureAppConfiguration((_, config) =>
        {
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:RecipeManager"] = "Host=localhost;Port=5432;Database=x;Username=x;Password=x",
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<IRecipeService>();
            services.AddScoped(_ => RecipeService);

            services.RemoveAll<IIngredientService>();
            services.AddScoped(_ => IngredientService);

            services.RemoveAll<ICategoryService>();
            services.AddScoped(_ => CategoryService);
        });
    }
}
