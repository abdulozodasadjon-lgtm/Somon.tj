using Application.DTOs;
using Application.Responses;
using Domain.Filters;

namespace Application.Interfaces;

public interface IReviewService
{
    Task<PagedResponse<List<ReviewDto>>> GetReviewsAsync(ReviewFilter filter, CancellationToken cancellationToken = default);
    Task<ReviewDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ReviewSummaryDto?> GetSummaryAsync(int userId, CancellationToken cancellationToken = default);
    Task<ReviewDto?> CreateAsync(ReviewDto dto, CancellationToken cancellationToken = default);
    Task<bool> UpdateAsync(int id, ReviewDto dto, CancellationToken cancellationToken = default);
    Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default);
}
