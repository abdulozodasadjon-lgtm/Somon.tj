using System.Net;

public class ApiResponse<T>
{
    public HttpStatusCode StatusCode {get; set; }
    public bool IsSuccess {get; set; }
    public string Message {get; set; }=null!;
    public T? Data {get; set;}
}