using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class CampfireService(ICampfireRepository fires, TimeProvider clock)
{
    public Campfire Get(Guid userId) => AddLogs(userId, 0).Fire;

    public (Campfire Fire, int Added) AddLogs(Guid userId, int amount)
    {
        var now = clock.GetUtcNow();
        var fire = fires.Find(userId) ?? new Campfire { UserId = userId, UpdatedAt = now };
        int hours = Math.Max(0, (int)(now - fire.UpdatedAt).TotalHours);
        int current = Math.Max(0, fire.Logs - hours);
        int added = Math.Min(amount, 100 - current);

        // У горящего костра сохраняем неполный час. У потухшего отсчёт начинается заново.
        fire.UpdatedAt = current == 0 ? now : fire.UpdatedAt.AddHours(hours);
        fire.Logs = current + added;
        if (amount > 0) fires.Save(fire);
        return (fire, added);
    }
}
