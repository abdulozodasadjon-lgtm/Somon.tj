using System.ComponentModel.DataAnnotations;

namespace Domain.Filters;

public class ReviewFilter
{
    [Range(1, int.MaxValue)]
    public int? UserId { get; set; }

    [Range(1, 5)]
    public int? Rating { get; set; }

    public string? Comment { get; set; }

    [Range(1, int.MaxValue)]
    public int Page { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;
}
