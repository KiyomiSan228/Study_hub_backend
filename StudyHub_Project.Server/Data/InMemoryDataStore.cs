using StudyHub_Project.Server.Models;
using System.Collections.Concurrent;

namespace StudyHub_Project.Server.Data;

// Общие данные пользователей на время работы сервера.
public class InMemoryDataStore
{
    public Dictionary<Guid, UserAccount> Users { get; } = new();
    public Dictionary<long, StudyTask> Tasks { get; } = new();
    public Dictionary<long, Note> Notes { get; } = new();
    public Dictionary<Guid, Campfire> Fires { get; } = new();
    public Dictionary<long, FocusSession> Sessions { get; } = new();
    public List<LoginAttempt> Attempts { get; } = new();
    public ConcurrentDictionary<string, (Guid UserId, DateTimeOffset Expires)> Tokens { get; } = new();
    public long NextId { get; set; } = 1;
}
