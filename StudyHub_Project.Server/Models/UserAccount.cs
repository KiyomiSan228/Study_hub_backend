using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.Models;

public class UserAccount
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    [JsonIgnore]
    public string PasswordHash { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
}
