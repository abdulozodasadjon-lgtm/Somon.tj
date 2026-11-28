using Application.DTOs;
using Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FavoritesController : ControllerBase
{
    private readonly IFavoriteService _service;
    public FavoritesController(IFavoriteService service) => _service = service;

    [HttpGet] public async Task<ActionResult<List<FavoriteDto>>> GetAll(CancellationToken ct) => Ok(await _service.GetAllAsync(ct));
    [HttpGet("{id:int}")] public async Task<ActionResult<FavoriteDto>> GetById(int id, CancellationToken ct) => await _service.GetByIdAsync(id, ct) is { } item ? Ok(item) : NotFound();
    [HttpPost] public async Task<ActionResult<FavoriteDto>> Create(FavoriteDto dto, CancellationToken ct) { var item = await _service.CreateAsync(dto, ct); return CreatedAtAction(nameof(GetById), new { id = item.Id }, item); }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, FavoriteDto dto, CancellationToken ct) => await _service.UpdateAsync(id, dto, ct) ? NoContent() : NotFound();
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id, CancellationToken ct) => await _service.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
