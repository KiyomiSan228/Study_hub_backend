using System.Text.Json.Serialization;

namespace StudyHub_Project.Server.Models
{
    public class StudyTask
    {
        public long Id { get; set; }

        [JsonIgnore]
        public Guid UserId { get; set; }

        public string Title { get; set; } = "";
        public string? Description { get; set; }
        public DateOnly Date { get; set; }
        public TaskDifficulty Difficulty { get; set; }
        public StudyTaskStatus Status { get; set; }
        public int Points => Status != StudyTaskStatus.Completed ? 0 : Difficulty switch
        {
            TaskDifficulty.Easy => 10,
            TaskDifficulty.Medium => 20,
            TaskDifficulty.Hard => 30,
            _ => throw new InvalidOperationException("Неизвестный уровень сложности")
        };

        [JsonIgnore]
        public int LogReward => Difficulty switch
        {
            TaskDifficulty.Easy => 5,
            TaskDifficulty.Medium => 10,
            TaskDifficulty.Hard => 15,
            _ => throw new InvalidOperationException("Неизвестный уровень сложности")
        };

        public DateTimeOffset CreatedAt { get; set; }
        public DateTimeOffset? CompletedAt { get; set; }
    }
}
