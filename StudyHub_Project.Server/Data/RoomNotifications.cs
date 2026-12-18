using System.Collections.Concurrent;

namespace StudyHub_Project.Server.Data;

// Только разовые уведомления для открытых вкладок. Права доступа проверяются в БД.
public class RoomNotifications
{
    public ConcurrentDictionary<Guid, string> Notices { get; } = new();
    public ConcurrentDictionary<long, ConcurrentDictionary<Guid, bool>> LinkReaders { get; } = new();
}
