using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;

namespace StudyHub_Project.Server.Services;

// Дедлайн вычисляется из меток времени, а не количества срабатываний таймера.
public class ExpirationWorker(IServiceScopeFactory scopes,
    ILogger<ExpirationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            using var scope = scopes.CreateScope();
            var provider = scope.ServiceProvider;
            var db = provider.GetRequiredService<Database>();
            try
            {
                using var transaction = db.Begin();
                provider.GetRequiredService<RoomService>().Expire();
                var focus = provider.GetRequiredService<FocusService>();
                var sessions = provider.GetRequiredService<IFocusSessionRepository>();
                foreach (var id in sessions.DueUsers())
                    focus.Active(id);
                transaction.Commit();
            }
            catch (Exception error)
            {
                logger.LogError(error, "Не удалось обновить состояние комнат и фокуса");
                await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                continue;
            }
            await provider.GetRequiredService<LiveUpdates>().PublishAsync();
        }
    }
}
