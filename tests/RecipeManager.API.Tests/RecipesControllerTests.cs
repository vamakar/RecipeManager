using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Domain.Units;

namespace RecipeManager.API.Tests;

[Collection(ApiCollection.Name)]
public sealed class RecipesControllerTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public RecipesControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private static RecipeDto SampleRecipeDto() => new(
        Id: 1,
        Title: "Борщ",
        Description: "Суп",
        Instructions: "Варить 40 минут",
        PrepTimeMinutes: 20,
        CookTimeMinutes: 40,
        TotalTimeMinutes: 60,
        Servings: 4,
        CreatedAt: new DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
        UpdatedAt: null,
        Ingredients: [new RecipeIngredientDto(1, "Соль", 5, Unit.Gram, null, 0)],
        Categories: [new CategoryDto(10, "Супы")]);

    [Fact]
    public async Task Get_returns_recipe()
    {
        _factory.RecipeService.GetAsync(1, Arg.Any<CancellationToken>())
            .Returns(SampleRecipeDto());

        var response = await _client.GetAsync("/api/recipes/1");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Should().Contain("\"title\":\"Борщ\"");
    }

    [Fact]
    public async Task Get_serializes_unit_as_string()
    {
        _factory.RecipeService.GetAsync(1, Arg.Any<CancellationToken>())
            .Returns(SampleRecipeDto());

        var response = await _client.GetAsync("/api/recipes/1");
        var body = await response.Content.ReadAsStringAsync();

        body.Should().Contain("\"unit\":\"Gram\"");
    }

    [Fact]
    public async Task Get_returns_404_problem_when_not_found()
    {
        _factory.RecipeService.GetAsync(99, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RecipeDto>(new NotFoundException("Recipe", 99)));

        var response = await _client.GetAsync("/api/recipes/99");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        response.Content.Headers.ContentType!.MediaType.Should().Be("application/problem+json");
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(404);
        problem.Title.Should().Be("Запись не найдена");
    }

    [Fact]
    public async Task Create_returns_201_with_location()
    {
        _factory.RecipeService.CreateAsync(Arg.Any<SaveRecipeRequest>(), Arg.Any<CancellationToken>())
            .Returns(SampleRecipeDto());

        var request = new SaveRecipeRequest
        {
            Title = "Борщ",
            Instructions = "Варить",
            Servings = 4,
            Ingredients = [new RecipeIngredientInput { IngredientId = 1, Quantity = 5, Unit = Unit.Gram }],
        };

        var response = await _client.PostAsJsonAsync("/api/recipes", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location.Should().NotBeNull();
        response.Headers.Location!.ToString().Should().EndWith("/api/recipes/1");
    }

    [Fact]
    public async Task Create_returns_400_problem_with_validation_errors()
    {
        _factory.RecipeService.CreateAsync(Arg.Any<SaveRecipeRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RecipeDto>(
                new FluentValidation.ValidationException(
                [
                    new FluentValidation.Results.ValidationFailure("Title", "Название рецепта обязательно."),
                ])));

        var response = await _client.PostAsJsonAsync("/api/recipes", new SaveRecipeRequest { Servings = 0 });

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Title.Should().Be("Ошибка валидации");
        problem.Extensions.Should().ContainKey("errors");
    }

    [Fact]
    public async Task Create_returns_409_problem_on_conflict()
    {
        _factory.RecipeService.CreateAsync(Arg.Any<SaveRecipeRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RecipeDto>(new ConflictException("Ингредиент уже добавлен")));

        var response = await _client.PostAsJsonAsync("/api/recipes", new SaveRecipeRequest { Servings = 4 });

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(409);
    }

    [Fact]
    public async Task Delete_returns_204_no_content()
    {
        _factory.RecipeService.DeleteAsync(1, Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var response = await _client.DeleteAsync("/api/recipes/1");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Delete_returns_404_when_missing()
    {
        _factory.RecipeService.DeleteAsync(99, Arg.Any<CancellationToken>())
            .Returns(Task.FromException(new NotFoundException("Recipe", 99)));

        var response = await _client.DeleteAsync("/api/recipes/99");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
