using Application.DTOs;
using Application.Interfaces;
using Application.Responses;
using Domain.Entities;
using Domain.Filters;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service) => _service = service;

    [HttpGet]
    [AllowAnonymous]
    public async Task<ActionResult<PagedResponse<List<Product>>>> GetAll([FromQuery] ProductFilter filter)
        => Ok(await _service.GetProductsAsync(filter));

    [HttpGet("{id:int}")]
    [AllowAnonymous]
    public async Task<ActionResult<ApiResponse<Product>>> GetById(int id)
    {
        var response = await _service.GetProductAsync(id);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductDto dto)
    {
        var userId = GetCurrentUserId();
        if (userId is null)
        {
            return Unauthorized();
        }

        if (!User.IsInRole("Admin") || dto.UserId == 0)
        {
            dto.UserId = userId.Value;
        }

        var response = await _service.AddProductAsync(dto);
        return response.IsSuccess ? Ok(response) : BadRequest(response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductDto dto)
    {
        var existing = await _service.GetProductAsync(id);
        if (!existing.IsSuccess || existing.Data is null)
        {
            return NotFound(existing);
        }

        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        if (!User.IsInRole("Admin") && existing.Data.UserId != userId.Value)
        {
            return Forbid();
        }

        if (!User.IsInRole("Admin"))
        {
            dto.UserId = existing.Data.UserId;
        }

        var response = await _service.UpdateProductAsync(id, dto);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var existing = await _service.GetProductAsync(id);
        if (!existing.IsSuccess || existing.Data is null)
        {
            return NotFound(existing);
        }

        var userId = GetCurrentUserId();
        if (userId is null) return Unauthorized();

        if (!User.IsInRole("Admin") && existing.Data.UserId != userId.Value)
        {
            return Forbid();
        }

        var response = await _service.DeleteProductAsync(id);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }

    private int? GetCurrentUserId()
        => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)
            ? userId
            : null;
}
