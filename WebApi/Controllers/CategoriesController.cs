using Application.DTOs;
using Application.Interfaces;
using Domain.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CategoriesController : ControllerBase
{
    private readonly ICategoryService _service;
    public CategoriesController(ICategoryService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<List<CategoryDto>>> GetAll([FromQuery] CategoryFilter filter, CancellationToken ct)
        => Ok(await _service.GetAllAsync(filter, ct));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<CategoryDto>> GetById(int id, CancellationToken ct)
    {
        var item = await _service.GetByIdAsync(id, ct);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<ActionResult<CategoryDto>> Create(CategoryDto dto, CancellationToken ct)
    {
        var item = await _service.CreateAsync(dto, ct);
        return item is null
            ? BadRequest(new { message = "Parent category not found." })
            : CreatedAtAction(nameof(GetById), new { id = item.Id }, item);
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, CategoryDto dto, CancellationToken ct)
    {
        if (await _service.GetByIdAsync(id, ct) is null) return NotFound();
        return await _service.UpdateAsync(id, dto, ct)
            ? NoContent()
            : BadRequest(new { message = "Parent category is invalid or would create a cycle." });
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        if (await _service.GetByIdAsync(id, ct) is null) return NotFound();
        if (await _service.HasDependenciesAsync(id, ct)) return Conflict("Category has products or subcategories.");
        await _service.DeleteAsync(id, ct);
        return NoContent();
    }
}
