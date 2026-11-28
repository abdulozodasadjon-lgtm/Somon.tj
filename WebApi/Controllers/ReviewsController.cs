using Application.DTOs;
using Application.Interfaces;
using Application.Responses;
using Domain.Filters;
using Microsoft.AspNetCore.Mvc;

namespace WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReviewsController : ControllerBase
{
    private readonly IReviewService _service;

    public ReviewsController(IReviewService service) => _service = service;

    [HttpGet]
    public async Task<ActionResult<PagedResponse<List<ReviewDto>>>> GetAll(
        [FromQuery] ReviewFilter filter,
        CancellationToken cancellationToken)
        => Ok(await _service.GetReviewsAsync(filter, cancellationToken));

    [HttpGet("{id:int}")]
    public async Task<ActionResult<ReviewDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var review = await _service.GetByIdAsync(id, cancellationToken);
        return review is null ? NotFound() : Ok(review);
    }

    [HttpGet("users/{userId:int}/summary")]
    public async Task<ActionResult<ReviewSummaryDto>> GetUserSummary(
        int userId,
        CancellationToken cancellationToken)
    {
        var summary = await _service.GetSummaryAsync(userId, cancellationToken);
        return summary is null ? NotFound() : Ok(summary);
    }

    [HttpPost]
    public async Task<ActionResult<ReviewDto>> Create(ReviewDto dto, CancellationToken cancellationToken)
    {
        var review = await _service.CreateAsync(dto, cancellationToken);
        return review is null
            ? BadRequest(new { message = "User not found." })
            : CreatedAtAction(nameof(GetById), new { id = review.Id }, review);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ReviewDto dto, CancellationToken cancellationToken)
    {
        if (id != dto.Id && dto.Id != 0)
        {
            return BadRequest(new { message = "Route id and review id do not match." });
        }

        return await _service.UpdateAsync(id, dto, cancellationToken) ? NoContent() : NotFound();
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken cancellationToken)
        => await _service.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
