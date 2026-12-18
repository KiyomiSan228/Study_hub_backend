namespace StudyHub_Project.Server.DTOs;

public record DailyActivity(DateOnly Date, int Completed);

public record DifficultyCounts(int Easy, int Medium, int Hard);

public class StatisticsResponse
{
    public bool HasData { get; init; }
    public int Points { get; init; }
    public int TotalPoints { get; init; }
    public int Completed { get; init; }
    public int Failed { get; init; }
    public required DifficultyCounts ByDifficulty { get; init; }
    public long FocusSeconds { get; init; }
    public required List<DailyActivity> Activity { get; init; }
}
