using Application.DTOs;
using Application.Interfaces;
using Application.Responses;
using Domain.Entities;
using Domain.Filters;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ProductsController : ControllerBase
{
    private readonly IProductService _service;

    public ProductsController(IProductService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResponse<List<Product>>>> GetAll([FromQuery] ProductFilter filter)
        => Ok(await _service.GetProductsAsync(filter));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ApiResponse<Product>>> GetById(int id)
    {
        var response = await _service.GetProductAsync(id);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ProductDto dto)
    {
        var response = await _service.AddProductAsync(dto);
        return response.IsSuccess ? Ok(response) : BadRequest(response);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ProductDto dto)
    {
        var response = await _service.UpdateProductAsync(id, dto);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var response = await _service.DeleteProductAsync(id);
        return response.IsSuccess ? Ok(response) : NotFound(response);
    }
}
