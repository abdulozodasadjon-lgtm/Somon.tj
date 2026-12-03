using System.Security.Claims;
using Domain.Entities;
using Infrastructure.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace WebApi.Controllers;

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class FavoritesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<List<FavoriteResponse>>> GetAll(CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var items = await db.Favorites.AsNoTracking()
            .Where(item => item.UserId == userId.Value)
            .Select(item => new FavoriteResponse(item.Id, item.ProductId, item.CreatedAt))
            .ToListAsync(cancellationToken);
        return Ok(items);
    }

    [HttpGet("{id:int}")]
    public async Task<ActionResult<FavoriteResponse>> GetById(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();

        var item = await db.Favorites.AsNoTracking()
            .Where(favorite => favorite.Id == id && favorite.UserId == userId.Value)
            .Select(favorite => new FavoriteResponse(
                favorite.Id,
                favorite.ProductId,
                favorite.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<ActionResult<FavoriteResponse>> Create(
        FavoriteRequest dto,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        if (!await db.Products.AnyAsync(product => product.Id == dto.ProductId, cancellationToken))
        {
            return BadRequest(new { message = "Product not found." });
        }

        var item = new Favorite
        {
            UserId = userId.Value,
            ProductId = dto.ProductId,
            CreatedAt = DateTime.UtcNow
        };
        db.Favorites.Add(item);
        await db.SaveChangesAsync(cancellationToken);
        var response = new FavoriteResponse(item.Id, item.ProductId, item.CreatedAt);
        return CreatedAtAction(nameof(GetById), new { id = item.Id }, response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id,
        FavoriteRequest dto,
        CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var item = await db.Favorites.FirstOrDefaultAsync(
            favorite => favorite.Id == id && favorite.UserId == userId.Value,
            cancellationToken);
        if (item is null) return NotFound();
        if (!await db.Products.AnyAsync(product => product.Id == dto.ProductId, cancellationToken))
        {
            return BadRequest(new { message = "Product not found." });
        }

        item.ProductId = dto.ProductId;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
    {
        var userId = GetUserId();
        if (userId is null) return Unauthorized();
        var item = await db.Favorites.FirstOrDefaultAsync(
            favorite => favorite.Id == id && favorite.UserId == userId.Value,
            cancellationToken);
        if (item is null) return NotFound();

        db.Favorites.Remove(item);
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private int? GetUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;
}

public sealed class FavoriteRequest
{
    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue)]
    public int ProductId { get; init; }
}

public sealed record FavoriteResponse(int Id, int ProductId, DateTime CreatedAt);
