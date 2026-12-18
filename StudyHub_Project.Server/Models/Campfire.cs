using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.Models;

public class Campfire
{
    [JsonIgnore]
    public Guid UserId { get; set; }
    public int Logs { get; set; }
    public string State => Logs switch
    {
        0 => "out",
        < 30 => "smoldering",
        < 70 => "burning",
        _ => "blazing"
    };

    public int? LogsToNextState => Logs switch
    {
        0 => 1,
        < 30 => 30 - Logs,
        < 70 => 70 - Logs,
        _ => null
    };

    public DateTimeOffset UpdatedAt { get; set; }
}
