namespace Application.DTOs;

public class ReviewSummaryDto
{
    public int UserId { get; set; }
    public double AverageRating { get; set; }
    public int TotalReviews { get; set; }
}
