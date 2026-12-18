using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.SignalR;
using StudyHub_Project.Server.Data;

namespace StudyHub_Project.Server.Services;

// Данные клиент запрашивает через обычный API, где сервер проверяет права доступа.
[Authorize]
public class StudyHubHub : Hub { }

public class LiveUpdates(IHubContext<StudyHubHub> hub, TimeProvider clock,
    ILogger<LiveUpdates> logger) : IAsyncActionFilter
{
    private readonly HashSet<string> recipients = new();
    private bool publicRoomChanged;

    public void ForUser(Guid id) => recipients.Add(id.ToString());

    public void ForMembers(Room room)
    {
        foreach (var id in room.Members.Keys) ForUser(id);
    }

    public void ForRoom(Room room, bool wasPublic = false)
    {
        if (wasPublic || !room.IsPrivate) publicRoomChanged = true;
        ForMembers(room);
        // Для следующего обновления клиент повторно открывает карточку по действующей ссылке.
        foreach (var reader in room.LinkReaders) ForUser(reader);
        room.LinkReaders.Clear();
        foreach (var invitation in room.Invitations)
            if (invitation.ExpiresAt > clock.GetUtcNow()) ForUser(invitation.Recipient);
    }

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // Отправляем уведомления после обработки запроса и освобождения общей блокировки.
        var result = await next();
        if (result.Exception == null) await PublishAsync();
    }

    public async Task PublishAsync()
    {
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
