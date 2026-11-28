using System.ComponentModel.DataAnnotations;

namespace Domain.Filters;

public class ProductFilter : IValidatableObject
{
    [Range(1, int.MaxValue)]
    public int PageNumber { get; set; } = 1;

    [Range(1, 100)]
    public int PageSize { get; set; } = 10;

    public string? Search { get; set; }
    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? City { get; set; }
    public string? Address { get; set; }

    [Range(1, int.MaxValue)]
    public int? CategoryId { get; set; }

    [Range(1, int.MaxValue)]
    public int? UserId { get; set; }

    public decimal? Price { get; set; }

    public decimal? MinPrice { get; set; }

    public decimal? MaxPrice { get; set; }

    public bool? IsActive { get; set; } = true;

    [Required]
    [RegularExpression("^(newest|price|title)$", ErrorMessage = "SortBy must be newest, price, or title.")]
    public string SortBy { get; set; } = "newest";

    public bool Descending { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price < 0 || MinPrice < 0 || MaxPrice < 0
            || Price > 999999999 || MinPrice > 999999999 || MaxPrice > 999999999)
        {
            yield return new ValidationResult("Price filters are outside the allowed range.");
        }

        if (MinPrice.HasValue && MaxPrice.HasValue && MinPrice > MaxPrice)
        {
            yield return new ValidationResult(
                "MinPrice must be less than or equal to MaxPrice.",
                [nameof(MinPrice), nameof(MaxPrice)]);
        }
    }
}
