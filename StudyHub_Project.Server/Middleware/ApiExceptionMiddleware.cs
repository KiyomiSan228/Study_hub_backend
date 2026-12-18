using Npgsql;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Middleware;

public class ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (ApiException error) when (!context.Response.HasStarted)
        {
            context.Response.StatusCode = error.StatusCode;
            await context.Response.WriteAsJsonAsync(new { message = error.Message });
        }
        catch (PostgresException error) when (!context.Response.HasStarted &&
            error.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Между проверкой и вставкой другой запрос мог занять то же значение.
            var message = error.ConstraintName switch
            {
                "users_email_key" or "users_email_lower_idx" => "Этот e-mail уже используется",
                "users_username_lower_idx" => "Этот юзернейм уже используется",
                "users_phone_key" => "Этот номер уже используется",
                "rooms_active_slug_idx" => "Этот адрес комнаты уже используется",
                _ => "Данные уже изменились. Обновите страницу"
            };
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            await context.Response.WriteAsJsonAsync(new { message });
        }
        catch (NpgsqlException error) when (!context.Response.HasStarted && error.IsTransient)
        {
            logger.LogError(error, "Ошибка подключения к PostgreSQL");
            context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
            await context.Response.WriteAsJsonAsync(new { message = FailureMessage(context.Request) });
        }
        catch (Exception error) when (!context.Response.HasStarted)
        {
            logger.LogError(error, "Необработанная ошибка сервера");
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            await context.Response.WriteAsJsonAsync(new { message = FailureMessage(context.Request) });
        }
    }

    // Подробности сбоя остаются в логе. Пользователь видит, какое действие не удалось.
    private static string FailureMessage(HttpRequest request)
    {
        string? controller = request.RouteValues["controller"]?.ToString();
        string? action = request.RouteValues["action"]?.ToString();
        return (controller, action) switch
        {
            ("Auth", "Register") => "Не удалось создать аккаунт. Попробуйте позже",
            ("Auth", "Login") => "Не удалось войти. Попробуйте позже",
            ("Account", "Delete") => "Не удалось удалить аккаунт. Попробуйте позже",
            (_, "Update" or "ChangePassword") => "Не удалось сохранить. Попробуйте позже",
            ("Tasks", "Create") => "Не удалось создать задачу. Попробуйте позже",
            ("Tasks", "Get") => "Не удалось загрузить задачи. Попробуйте позже",
            ("Tasks", "Complete") => "Не удалось завершить задачу. Попробуйте ещё раз",
            ("Tasks", "Fail") => "Не удалось обновить задачу. Попробуйте позже",
            ("Tasks", "Delete") => "Не удалось удалить задачу. Попробуйте позже",
            ("Focus", "Start") => "Не удалось запустить фокус. Попробуйте позже",
            ("Focus", "Pause" or "Resume") => "Не удалось изменить состояние фокуса. Попробуйте ещё раз",
            ("Notes", "Create") => "Не удалось сохранить запись. Попробуйте позже",
            ("Notes", "Get") => "Не удалось загрузить записи. Попробуйте позже",
            ("Notes", "Delete") => "Не удалось удалить. Попробуйте позже",
            ("Statistics", "Get") => "Не удалось загрузить статистику. Попробуйте позже",
            ("Campfire", "Get") => "Не удалось загрузить костёр. Попробуйте позже",
            ("Friends", "Search" or "Card") => "Не удалось открыть карточку пользователя. Попробуйте позже",
            ("Rooms", "Create") => "Не удалось создать комнату. Попробуйте позже",
            ("Rooms", "Search") => "Не удалось загрузить список комнат. Попробуйте позже",
            ("Rooms", "Invite") => "Не удалось отправить приглашение. Попробуйте позже",
            ("Rooms", "Leave") => "Не удалось покинуть комнату. Попробуйте позже",
            ("Rooms", "Send") => "Не удалось отправить сообщение. Попробуйте позже",
            _ => "Не удалось выполнить действие. Попробуйте позже"
        };
    }
}
