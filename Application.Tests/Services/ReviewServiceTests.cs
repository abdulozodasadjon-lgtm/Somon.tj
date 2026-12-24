using Application.DTOs;
using Application.Services;
using Domain.Entities;
using Domain.Filters;
using Domain.Interfaces;

namespace Application.Tests.Services;

public class ReviewServiceTests
{
    private readonly Mock<IReviewRepo> _repo = new();
    private readonly ReviewService _service;

    public ReviewServiceTests() => _service = new ReviewService(_repo.Object);

    [Fact]
    public async Task GetReviewsAsync_NormalizesFilterAndMaps()
    {
        ReviewFilter? passed = null;
        _repo.Setup(r => r.GetReviews(It.IsAny<ReviewFilter>(), default))
            .Callback<ReviewFilter, CancellationToken>((f, _) => passed = f)
            .ReturnsAsync((new List<Review> { new() { Id = 1, UserId = 2, Rating = 5, Comment = "Great" } }, 1));

        var result = await _service.GetReviewsAsync(new ReviewFilter { Page = 0, PageSize = 1000, Comment = " nice " });

        Assert.Equal(1, passed!.Page);
        Assert.Equal(100, passed.PageSize);
        Assert.Equal("nice", passed.Comment);
        Assert.Single(result.Data);
        Assert.Equal(5, result.Data[0].Rating);
        Assert.Equal(1, result.TotalCount);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ReturnsNull()
    {
        _repo.Setup(r => r.GetReview(1, default)).ReturnsAsync((Review?)null);

        Assert.Null(await _service.GetByIdAsync(1));
    }

    [Fact]
    public async Task GetSummaryAsync_UserMissing_ReturnsNull()
    {
        _repo.Setup(r => r.UserExists(3, default)).ReturnsAsync(false);

        Assert.Null(await _service.GetSummaryAsync(3));
        _repo.Verify(r => r.GetRatingSummary(It.IsAny<int>(), default), Times.Never);
    }

    [Fact]
    public async Task GetSummaryAsync_NoReviews_ReturnsZeroAverage()
    {
        _repo.Setup(r => r.UserExists(3, default)).ReturnsAsync(true);
        _repo.Setup(r => r.GetRatingSummary(3, default)).ReturnsAsync(((double?)null, 0));

        var result = await _service.GetSummaryAsync(3);

        Assert.NotNull(result);
        Assert.Equal(0, result!.AverageRating);
        Assert.Equal(0, result.TotalReviews);
    }

    [Fact]
    public async Task GetSummaryAsync_WithReviews_ReturnsAverage()
    {
        _repo.Setup(r => r.UserExists(3, default)).ReturnsAsync(true);
        _repo.Setup(r => r.GetRatingSummary(3, default)).ReturnsAsync(((double?)4.5, 2));

        var result = await _service.GetSummaryAsync(3);

        Assert.Equal(3, result!.UserId);
        Assert.Equal(4.5, result.AverageRating);
        Assert.Equal(2, result.TotalReviews);
    }

    [Fact]
    public async Task CreateAsync_UserMissing_ReturnsNull()
    {
        _repo.Setup(r => r.UserExists(1, default)).ReturnsAsync(false);

        var result = await _service.CreateAsync(new ReviewDto { UserId = 1, Rating = 4, Comment = "ok" });

        Assert.Null(result);
        _repo.Verify(r => r.AddReview(It.IsAny<Review>(), default), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_Valid_TrimsCommentAndSetsCreatedAt()
    {
        _repo.Setup(r => r.UserExists(1, default)).ReturnsAsync(true);
        _repo.Setup(r => r.AddReview(It.IsAny<Review>(), default))
            .ReturnsAsync((Review r, CancellationToken _) => { r.Id = 42; return r; });
        var before = DateTime.UtcNow;

        var result = await _service.CreateAsync(new ReviewDto { UserId = 1, Rating = 4, Comment = "  good seller " });

        Assert.NotNull(result);
        Assert.Equal(42, result!.Id);
        Assert.Equal("good seller", result.Comment);
        Assert.InRange(result.CreatedAt, before, DateTime.UtcNow);
    }

    [Fact]
    public async Task UpdateAsync_ReviewMissing_ReturnsFalse()
    {
        _repo.Setup(r => r.GetReview(1, default)).ReturnsAsync((Review?)null);

        Assert.False(await _service.UpdateAsync(1, new ReviewDto { UserId = 1, Comment = "x" }));
    }

    [Fact]
    public async Task UpdateAsync_UserMissing_ReturnsFalse()
    {
        _repo.Setup(r => r.GetReview(1, default)).ReturnsAsync(new Review { Id = 1, Comment = "a" });
        _repo.Setup(r => r.UserExists(2, default)).ReturnsAsync(false);

        Assert.False(await _service.UpdateAsync(1, new ReviewDto { UserId = 2, Comment = "x" }));
        _repo.Verify(r => r.UpdateReview(It.IsAny<Review>(), default), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_Valid_UpdatesFields()
    {
        var review = new Review { Id = 1, UserId = 1, Rating = 1, Comment = "bad" };
        _repo.Setup(r => r.GetReview(1, default)).ReturnsAsync(review);
        _repo.Setup(r => r.UserExists(2, default)).ReturnsAsync(true);
        _repo.Setup(r => r.UpdateReview(review, default)).ReturnsAsync(true);

        var result = await _service.UpdateAsync(1, new ReviewDto { UserId = 2, Rating = 5, Comment = " great " });

        Assert.True(result);
        Assert.Equal(2, review.UserId);
        Assert.Equal(5, review.Rating);
        Assert.Equal("great", review.Comment);
    }

    [Fact]
    public async Task DeleteAsync_DelegatesToRepo()
    {
        _repo.Setup(r => r.DeleteReview(8, default)).ReturnsAsync(false);

        Assert.False(await _service.DeleteAsync(8));
        _repo.Verify(r => r.DeleteReview(8, default), Times.Once);
    }
}
