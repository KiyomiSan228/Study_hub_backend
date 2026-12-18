namespace StudyHub_Project.Server.Data;

// Одна запись в login_attempts. Счётчик вычисляется по последним попыткам.
public class LoginAttempt
{
    public Guid? UserId { get; set; }
    public string Login { get; set; } = "";
    public bool Success { get; set; }
    public DateTimeOffset AttemptedAt { get; set; }
}
