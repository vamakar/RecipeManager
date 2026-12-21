using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc;
using NSubstitute;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;

namespace RecipeManager.API.Tests;

[Collection(ApiCollection.Name)]
public sealed class IngredientsControllerTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public IngredientsControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task List_returns_ingredients()
    {
        _factory.IngredientService.ListAsync(null, Arg.Any<CancellationToken>())
            .Returns([new IngredientDto(1, "Соль"), new IngredientDto(2, "Вода")]);

        var response = await _client.GetAsync("/api/ingredients");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<IngredientDto>>();
        list!.Select(i => i.Name).Should().Equal("Соль", "Вода");
    }

    [Fact]
    public async Task Get_returns_404_when_missing()
    {
        _factory.IngredientService.GetAsync(7, Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IngredientDto>(new NotFoundException("Ingredient", 7)));

        var response = await _client.GetAsync("/api/ingredients/7");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        problem!.Status.Should().Be(404);
    }

    [Fact]
    public async Task Create_returns_201_with_location()
    {
        _factory.IngredientService.CreateAsync(Arg.Any<SaveIngredientRequest>(), Arg.Any<CancellationToken>())
            .Returns(new IngredientDto(3, "Помидор"));

        var response = await _client.PostAsJsonAsync("/api/ingredients", new SaveIngredientRequest("Помидор"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/api/ingredients/3");
    }

    [Fact]
    public async Task Delete_returns_204()
    {
        _factory.IngredientService.DeleteAsync(1, Arg.Any<CancellationToken>())
            .Returns(Task.CompletedTask);

        var response = await _client.DeleteAsync("/api/ingredients/1");

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }
}
