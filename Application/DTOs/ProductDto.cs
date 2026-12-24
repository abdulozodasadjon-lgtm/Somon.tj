namespace Application.DTOs;

public class ProductDto
{
    public int CategoryId { get; set; }

    public int UserId { get; set; }

    public string? Title { get; set; }

    public string? Description { get; set; }

    public decimal Price { get; set; }

    public string? City { get; set; }

    public string? Address { get; set; }
}
