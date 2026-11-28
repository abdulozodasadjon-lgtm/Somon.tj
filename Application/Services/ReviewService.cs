using Application.DTOs;
using Application.Interfaces;
using Application.Responses;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Services;

public class ReviewService : IReviewService
{
    private readonly IReviewRepo _repository;

    public ReviewService(IReviewRepo repository) => _repository = repository;

    public async Task<PagedResponse<List<ReviewDto>>> GetReviewsAsync(
        ReviewFilter filter,
        CancellationToken cancellationToken = default)
    {
        var pageNumber = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var normalizedFilter = new ReviewFilter
        {
            UserId = filter.UserId,
            Rating = filter.Rating,
            Comment = filter.Comment?.Trim(),
            Page = pageNumber,
            PageSize = pageSize
        };
        var (reviews, totalCount) = await _repository.GetReviews(normalizedFilter, cancellationToken);

        return new PagedResponse<List<ReviewDto>>
        {
            Data = reviews.Select(ToDto).ToList(),
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<ReviewDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetReview(id, cancellationToken);
        return review is null ? null : ToDto(review);
    }

    public async Task<ReviewSummaryDto?> GetSummaryAsync(int userId, CancellationToken cancellationToken = default)
    {
        if (!await _repository.UserExists(userId, cancellationToken))
        {
            return null;
        }

        var (averageRating, totalCount) = await _repository.GetRatingSummary(userId, cancellationToken);
        return new ReviewSummaryDto
        {
            UserId = userId,
            AverageRating = averageRating ?? 0,
            TotalReviews = totalCount
        };
    }

    public async Task<ReviewDto?> CreateAsync(ReviewDto dto, CancellationToken cancellationToken = default)
    {
        if (!await _repository.UserExists(dto.UserId, cancellationToken))
        {
            return null;
        }

        var review = await _repository.AddReview(new Review
        {
            UserId = dto.UserId,
            Rating = dto.Rating,
            Comment = dto.Comment.Trim(),
            CreatedAt = DateTime.UtcNow
        }, cancellationToken);
        return ToDto(review);
    }

    public async Task<bool> UpdateAsync(int id, ReviewDto dto, CancellationToken cancellationToken = default)
    {
        var review = await _repository.GetReview(id, cancellationToken);
        if (review is null || !await _repository.UserExists(dto.UserId, cancellationToken))
        {
            return false;
        }

        review.UserId = dto.UserId;
        review.Rating = dto.Rating;
        review.Comment = dto.Comment.Trim();
        return await _repository.UpdateReview(review, cancellationToken);
    }

    public Task<bool> DeleteAsync(int id, CancellationToken cancellationToken = default)
        => _repository.DeleteReview(id, cancellationToken);

    private static ReviewDto ToDto(Review review)
    {
        return new ReviewDto
        {
            Id = review.Id,
            UserId = review.UserId,
            Rating = review.Rating,
            Comment = review.Comment,
            CreatedAt = review.CreatedAt
        };
    }
}
