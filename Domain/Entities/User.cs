using System.Text.Json.Serialization;

namespace Domain.Entities;

public class User
{
    public int Id { get; set; }
    public string Email { get; set; } = null!;
    [JsonIgnore]
    public string PasswordHash { get; set; } = null!;
    public string Role { get; set; } = "User";
}
