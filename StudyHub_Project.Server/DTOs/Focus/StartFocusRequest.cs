using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.DTOs.Focus;

// Опечатка в roomId не должна незаметно запустить личный таймер.
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class StartFocusRequest
{
    public int? PlannedSeconds { get; set; }
    public Guid? RoomId { get; set; }
    // Передаётся только после подтверждения переключения режима.
    public long? ReplaceSessionId { get; set; }
}
