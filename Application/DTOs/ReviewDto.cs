using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class ReviewDto
{
    public int Id { get; set; }

    [Range(1, int.MaxValue)]
    public int UserId { get; set; }

    [Range(1, 5)]
    public int Rating { get; set; }

    [Required, StringLength(2000, MinimumLength = 1)]
    public string Comment { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }
}
