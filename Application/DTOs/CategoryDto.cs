using System.ComponentModel.DataAnnotations;

namespace Application.DTOs;

public class CategoryDto
{
    public int Id { get; set; }

    [Required, StringLength(100, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000)]
    public string Description { get; set; } = string.Empty;

    [Range(1, int.MaxValue)]
    public int? ParentCategoryId { get; set; }

    public string? ParentCategoryName { get; set; }
}
