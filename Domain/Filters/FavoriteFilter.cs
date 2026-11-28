namespace Domain.Filters;

public class FavoriteFilter
{
    public int UserId { get; set; }
    public int ProductId { get; set; }
    public int Page {get; set;}=1;
    public int PageSize {get; set;}=10;
}
