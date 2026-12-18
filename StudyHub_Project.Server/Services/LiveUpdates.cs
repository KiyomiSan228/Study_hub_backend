using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using StudyHub_Project.Server.Data;

namespace StudyHub_Project.Server.Services;

// Данные клиент запрашивает через обычный API, где сервер проверяет права доступа.
[Authorize]
public class StudyHubHub : Hub { }

public class LiveUpdates(IHubContext<StudyHubHub> hub, TimeProvider clock,
    RoomNotifications notifications, ILogger<LiveUpdates> logger) : IAsyncActionFilter
{
    private readonly HashSet<string> recipients = new();
    private bool publicRoomChanged;
    private readonly Dictionary<Guid, string?> pendingNotices = new();
    private readonly HashSet<long> changedRooms = new();

    public void Notify(Guid user, string notice) => pendingNotices[user] = notice;

    public string? ReadNotice(Guid user)
    {
        if (!pendingNotices.TryGetValue(user, out var notice))
            notifications.Notices.TryGetValue(user, out notice);
        pendingNotices[user] = null;
        return notice;
    }

    public void WatchLink(long room, Guid user) =>
        notifications.LinkReaders.GetOrAdd(room, _ => new()).TryAdd(user, true);

    public void ForUser(Guid id) => recipients.Add(id.ToString());

    public void ForMembers(Room room)
    {
        foreach (var id in room.Members.Keys) ForUser(id);
    }

    public void ForRoom(Room room, bool wasPublic = false)
    {
        if (wasPublic || !room.IsPrivate) publicRoomChanged = true;
        ForMembers(room);
        changedRooms.Add(room.Id);
        foreach (var invitation in room.Invitations)
            if (invitation.ExpiresAt > clock.GetUtcNow()) ForUser(invitation.Recipient);
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Отправляем уведомления после обработки запроса и фиксации транзакции.
        var result = await next();
        if (result.Exception == null) await PublishAsync();
    }

    public async Task PublishAsync()
    {
        // Если запись в базе откатилась, не теряем уведомления и подписки.
        foreach (var (user, notice) in pendingNotices)
        {
            if (notice == null) notifications.Notices.TryRemove(user, out _);
            else notifications.Notices[user] = notice;
        }
        foreach (var id in changedRooms)
            if (notifications.LinkReaders.TryRemove(id, out var readers))
                foreach (var reader in readers.Keys) ForUser(reader);
        if (!publicRoomChanged && recipients.Count == 0) return;
        try
        {
            var clients = publicRoomChanged ? hub.Clients.All : hub.Clients.Users(recipients.ToList());
            await clients.SendAsync("Changed", "*");
        }
        catch (Exception error)
        {
            // Сбой оповещения не отменяет уже сохранённое действие.
            logger.LogWarning(error, "Не удалось отправить уведомление об обновлении коворкинга");
        }
    }
}
