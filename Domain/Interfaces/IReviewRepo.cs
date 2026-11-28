namespace Domain.Interfaces;

using Domain.Entities;
using Domain.Filters;

public interface IReviewRepo
{
    Task<(List<Review> Reviews, int TotalCount)> GetReviews(ReviewFilter filter, CancellationToken cancellationToken = default);
    Task<Review?> GetReview(int id, CancellationToken cancellationToken = default);
    Task<(double? AverageRating, int TotalCount)> GetRatingSummary(int userId, CancellationToken cancellationToken = default);
    Task<bool> UserExists(int userId, CancellationToken cancellationToken = default);
    Task<Review> AddReview(Review entity, CancellationToken cancellationToken = default);
    Task<bool> UpdateReview(Review entity, CancellationToken cancellationToken = default);
    Task<bool> DeleteReview(int id, CancellationToken cancellationToken = default);
}
