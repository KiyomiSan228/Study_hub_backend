using Microsoft.AspNetCore.Mvc.Filters;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Extensions;
using StudyHub_Project.Server.Services;

namespace StudyHub_Project.Server.Data;

// Запросы и фоновая служба работают с одними коллекциями по очереди.
public sealed class RequestGate
{
    public SemaphoreSlim Lock { get; } = new(1, 1);
}

public class InMemoryRequestFilter(RequestGate gate, IUserRepository users,
    TimeProvider clock, RoomService rooms) : IAsyncActionFilter
{
    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        await gate.Lock.WaitAsync(context.HttpContext.RequestAborted);
        try
        {
            // Пока запрос ждал, пользователь мог выйти из аккаунта.
            var user = context.HttpContext.User;
            if (user.FindFirst("token_hash") is { } hash &&
                users.Authenticate(hash.Value, clock.GetUtcNow()) != user.GetRequiredUserId())
                throw new ApiException(401, "Сессия недействительна");

            rooms.Expire();
            await next();
        }
        finally
        {
            gate.Lock.Release();
        }
    }
}
