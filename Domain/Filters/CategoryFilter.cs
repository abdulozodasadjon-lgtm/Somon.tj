namespace Domain.Filters;

public class CategoryFilter
{
    public string? Name { get; set; }
    public string? Description { get; set; }
    public string? Search { get; set; }
    public int? ParentCategoryId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 10;
}
