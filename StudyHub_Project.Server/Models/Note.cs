using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.Models;

public class Note
{
    public long Id { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }

    public string Title { get; set; } = "";

    public string Text { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
