using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.Models;

public class FocusPause
{
    [JsonIgnore] public long SessionId { get; set; }
    public DateTimeOffset PausedAt { get; set; }
    public DateTimeOffset? ResumedAt { get; set; }
}

public record FocusSegment(DateTimeOffset StartedAt, DateTimeOffset EndedAt);

public class FocusSession
{
    public long Id { get; set; }
    [JsonIgnore] public Guid UserId { get; set; }
    public Guid? RoomId { get; set; }
    public int PlannedSeconds { get; set; }
    public FocusSessionStatus Status { get; set; } = FocusSessionStatus.Active;
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public DateTimeOffset ServerTime { get; set; }
    public List<FocusPause> Pauses { get; } = new();

    // Пока таймер идёт, клиент сам прибавляет время от RunningSince.
    // Поэтому в Segments включаем только законченные интервалы работы.
    public DateTimeOffset? RunningSince => EndedAt != null ? null :
        Pauses.Count == 0 ? StartedAt : Pauses[^1].ResumedAt;

    public List<FocusSegment> Segments
    {
        get
        {
            var result = new List<FocusSegment>();
            var start = StartedAt;
            foreach (var pause in Pauses)
            {
                result.Add(new FocusSegment(start, pause.PausedAt));
                if (pause.ResumedAt == null) return result;
                start = pause.ResumedAt.Value;
            }
            if (EndedAt > start) result.Add(new FocusSegment(start, EndedAt.Value));
            return result;
        }
    }

    public long FocusedMs => Segments.Sum(s => (long)(s.EndedAt - s.StartedAt).TotalMilliseconds);
    public long FocusedSeconds => FocusedMs / 1000;

    [JsonIgnore]
    public DateTimeOffset? Deadline => RunningSince?.AddMilliseconds(PlannedSeconds * 1000L - FocusedMs);
}
