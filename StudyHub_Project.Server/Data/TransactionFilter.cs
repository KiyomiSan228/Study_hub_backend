using Microsoft.AspNetCore.Mvc.Filters;
using StudyHub_Project.Server.Controllers;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Data;

public class TransactionFilter(Database db, IUserRepository users, TimeProvider clock,
    RoomService rooms) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        // При исключении выход из using откатывает все изменения до отправки ответа.
        using var transaction = db.Begin();

        // Даже чтение комнаты или статистики может завершить просроченный таймер.
        if (context.Controller is RoomsController or FocusController or StatisticsController
            or FriendsController or AccountController ||
            context.Controller is AuthController && context.HttpContext.User.Identity?.IsAuthenticated == true)
            rooms.Expire();

        var user = context.HttpContext.User;
        if (user.FindFirst("token_hash") is { } hash &&
            users.Authenticate(hash.Value, clock.GetUtcNow()) != user.GetRequiredUserId())
            throw new ApiException(401, "Сессия недействительна");

        var result = await next();
        // При неверном пароле контроллер возвращает 400 или 423 без исключения.
        // Запись о неудачной попытке входа тоже должна сохраниться.
        if (result.Exception == null && !result.Canceled)
            transaction.Commit();
    }
}
