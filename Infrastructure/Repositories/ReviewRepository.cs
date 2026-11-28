using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;
using Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories;

public class ReviewRepository(AppDbContext context) : IReviewRepo
{
    public async Task<(List<Review> Reviews, int TotalCount)> GetReviews(
        ReviewFilter filter,
        CancellationToken cancellationToken = default)
    {
        IQueryable<Review> query = context.Reviews.AsNoTracking().Include(review => review.User);

        if (filter.UserId.HasValue)
        {
            query = query.Where(review => review.UserId == filter.UserId.Value);
        }

        if (filter.Rating.HasValue)
        {
            query = query.Where(review => review.Rating == filter.Rating.Value);
        }

        if (!string.IsNullOrWhiteSpace(filter.Comment))
        {
            var comment = filter.Comment.Trim().ToLower();
            query = query.Where(review => review.Comment.ToLower().Contains(comment));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var page = Math.Max(filter.Page, 1);
        var pageSize = Math.Clamp(filter.PageSize, 1, 100);
        var skip = (int)Math.Min((long)(page - 1) * pageSize, int.MaxValue);
        var reviews = await query
            .OrderByDescending(review => review.CreatedAt)
            .ThenBy(review => review.Id)
            .Skip(skip)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (reviews, totalCount);
    }

    public Task<Review?> GetReview(int id, CancellationToken cancellationToken = default)
    {
        return context.Reviews.AsNoTracking()
            .Include(review => review.User)
            .FirstOrDefaultAsync(review => review.Id == id, cancellationToken);
    }

    public async Task<(double? AverageRating, int TotalCount)> GetRatingSummary(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var query = context.Reviews.Where(review => review.UserId == userId);
        var totalCount = await query.CountAsync(cancellationToken);
        var averageRating = totalCount == 0
            ? null
            : await query.AverageAsync(review => (double?)review.Rating, cancellationToken);
        return (averageRating, totalCount);
    }

    public Task<bool> UserExists(int userId, CancellationToken cancellationToken = default)
    {
        return context.Users.AnyAsync(user => user.Id == userId, cancellationToken);
    }

    public async Task<Review> AddReview(Review review, CancellationToken cancellationToken = default)
    {
        await context.Reviews.AddAsync(review, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        return review;
    }

    public async Task<bool> UpdateReview(Review review, CancellationToken cancellationToken = default)
    {
        var existing = await context.Reviews
            .FirstOrDefaultAsync(item => item.Id == review.Id, cancellationToken);
        if (existing is null)
        {
            return false;
        }

        existing.UserId = review.UserId;
        existing.Rating = review.Rating;
        existing.Comment = review.Comment;
        return await context.SaveChangesAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteReview(int id, CancellationToken cancellationToken = default)
    {
        var review = await context.Reviews.FindAsync([id], cancellationToken);
        if (review is null)
        {
            return false;
        }

        context.Reviews.Remove(review);
        return await context.SaveChangesAsync(cancellationToken) > 0;
    }
}
