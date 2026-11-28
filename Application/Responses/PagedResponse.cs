namespace Application.Responses;

public class PagedResponse<T>
{
    public T Data { get; set; } = default!;

    public int PageNumber { get; set; }

    public int PageSize { get; set; }

    public int TotalCount { get; set; }

    public int TotalPages =>
        TotalCount == 0 || PageSize <= 0
            ? 0
            : (int)Math.Ceiling((double)TotalCount / PageSize);
}