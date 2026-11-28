using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class ProductDto : IValidatableObject
{
    [Range(1, int.MaxValue)]
    [Required]
    public int CategoryId { get; set; }

    [Range(1, int.MaxValue)]
    [Required]
    public int UserId { get; set; }
    
    [Required, StringLength(150, MinimumLength = 2)]
    public string? Title { get; set; }
    
    [Required, StringLength(4000)]
    public string? Description { get; set; } 
    
    public decimal Price { get; set; }
    

    [Required, StringLength(100)]
    public string? City { get; set; }
    
    [Required, StringLength(250)]
    public string? Address { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Price <= 0 || Price > 999999999)
        {
            yield return new ValidationResult(
                "Price must be greater than zero and within the supported range.",
                [nameof(Price)]);
        }
    }
}
