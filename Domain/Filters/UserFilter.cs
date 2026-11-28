namespace Domain.Filters;

public class UserFilter
{
    public string FullName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public int Age { get; set; }
    public string City { get; set; } = null!;
    public string Email { get; set; } = null!;
    public string PhoneNumber { get; set; } = null!;
    public int Page {get; set;}=1;
    public int PageSize {get; set;}=10;
}
