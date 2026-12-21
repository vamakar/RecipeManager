using Microsoft.AspNetCore.Mvc;
using RecipeManager.Application.Dtos;
using RecipeManager.Application.Services;

namespace RecipeManager.API.Controllers;

[ApiController]
[Route("api/ingredients")]
public sealed class IngredientsController(IIngredientService ingredients) : ControllerBase
{
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IngredientDto>> Get(int id, CancellationToken cancellationToken) =>
        Ok(await ingredients.GetAsync(id, cancellationToken));

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<IngredientDto>>> List(
        [FromQuery] string? search,
        CancellationToken cancellationToken) =>
        Ok(await ingredients.ListAsync(search, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<IngredientDto>> Create(SaveIngredientRequest request, CancellationToken cancellationToken)
    {
        var dto = await ingredients.CreateAsync(request, cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = dto.Id }, dto);
    }

    [HttpPut("{id:int}")]
    public async Task<ActionResult<IngredientDto>> Update(
        int id,
        SaveIngredientRequest request,
        CancellationToken cancellationToken) =>
        Ok(await ingredients.UpdateAsync(id, request, cancellationToken));

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        await ingredients.DeleteAsync(id, cancellationToken);
        return NoContent();
    }
}
