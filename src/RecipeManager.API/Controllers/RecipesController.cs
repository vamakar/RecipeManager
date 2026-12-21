using Microsoft.AspNetCore.Mvc;
using RecipeManager.Application.Common;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Services;

namespace RecipeManager.API.Controllers;

[ApiController]
[Route("api/recipes")]
public sealed class RecipesController(IRecipeService recipes) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<RecipeDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await recipes.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<ActionResult<PagedResult<RecipeSummaryDto>>> Search(
        [FromQuery] RecipeFilter filter,
        CancellationToken cancellationToken) =>
        Ok(await recipes.SearchAsync(filter, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<RecipeDto>> Create(SaveRecipeRequest request, CancellationToken cancellationToken)
    {
        var dto = await recipes.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<RecipeDto>> Update(
        int id,
        SaveRecipeRequest request,
        CancellationToken cancellationToken) =>
        Ok(await recipes.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await recipes.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
