using System.Net;
using System.Net.Http.Json;
using FluentAssertions;
using NSubstitute;
using RecipeManager.Application.Dtos;

namespace RecipeManager.API.Tests;

[Collection(ApiCollection.Name)]
public sealed class CategoriesControllerTests
{
    private readonly ApiFactory _factory;
    private readonly HttpClient _client;

    public CategoriesControllerTests(ApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task List_returns_categories()
    {
        _factory.CategoryService.ListAsync(Arg.Any<CancellationToken>())
            .Returns([new CategoryDto(1, "Супы"), new CategoryDto(2, "Десерты")]);

        var response = await _client.GetAsync("/api/categories");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var list = await response.Content.ReadFromJsonAsync<List<CategoryDto>>();
        list!.Select(c => c.Name).Should().Equal("Супы", "Десерты");
    }

    [Fact]
    public async Task Create_returns_201_with_location()
    {
        _factory.CategoryService.CreateAsync(Arg.Any<SaveCategoryRequest>(), Arg.Any<CancellationToken>())
            .Returns(new CategoryDto(5, "Салаты"));

        var response = await _client.PostAsJsonAsync("/api/categories", new SaveCategoryRequest("Салаты"));

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        response.Headers.Location!.ToString().Should().EndWith("/api/categories/5");
    }

    [Fact]
    public async Task Update_returns_updated_category()
    {
        _factory.CategoryService.UpdateAsync(2, Arg.Any<SaveCategoryRequest>(), Arg.Any<CancellationToken>())
            .Returns(new CategoryDto(2, "Горячее"));

        var response = await _client.PutAsJsonAsync("/api/categories/2", new SaveCategoryRequest("Горячее"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var dto = await response.Content.ReadFromJsonAsync<CategoryDto>();
        dto!.Name.Should().Be("Горячее");
    }
}
