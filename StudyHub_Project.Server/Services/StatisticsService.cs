using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class StatisticsService(ITaskRepository tasks, FocusService focus, TimeProvider clock)
{
    public StatisticsResponse Calculate(Guid userId, string period, DateOnly? from, DateOnly? to)
    {
        var today = UserTime.Day(clock.GetUtcNow());
        var end = period == "range" ? to : today;
        DateOnly? start = period switch
        {
            "day" => today,
            "week" => today.AddDays(-6),
            "month" => today.AddDays(-29),
            "range" => from,
            "all" => DateOnly.MinValue,
            _ => throw new ApiException(400, "Неизвестный период")
        };
        if (start > end)
            throw new ApiException(400, "Дата начала не может быть позже даты окончания");
        if (start == null || end == null || end == DateOnly.MaxValue)
            throw new ApiException(400, "Укажите корректный диапазон дат");

        var history = tasks.List(userId);
        var marked = history.Where(t => t.Status != StudyTaskStatus.Active && t.CompletedAt.HasValue &&
            UserTime.Day(t.CompletedAt.Value) >= start && UserTime.Day(t.CompletedAt.Value) <= end).ToList();
        var completed = marked.Where(t => t.Status == StudyTaskStatus.Completed).ToList();

        // Если сессия пересекает полночь, берём только часть каждого рабочего
        // интервала внутри выбранных дат. В Segments уже нет пауз.
        var left = period == "all" ? DateTime.MinValue : UserTime.StartOfDayUtc(start.Value);
        var right = UserTime.StartOfDayUtc(end.Value.AddDays(1));
        long focusedMs = 0;
        foreach (var session in focus.GetAll(userId))
        {
            if (session.Status == FocusSessionStatus.Active) continue;
            foreach (var segment in session.Segments)
            {
                var a = segment.StartedAt.UtcDateTime < left ? left : segment.StartedAt.UtcDateTime;
                var b = segment.EndedAt.UtcDateTime > right ? right : segment.EndedAt.UtcDateTime;
                if (b > a) focusedMs += (long)(b - a).TotalMilliseconds;
            }
        }

        return new StatisticsResponse
        {
            HasData = marked.Count > 0 || focusedMs > 0,
            Points = completed.Sum(t => t.Points),
            TotalPoints = history.Sum(t => t.Points),
            Completed = completed.Count,
            Failed = marked.Count(t => t.Status == StudyTaskStatus.Failed),
            ByDifficulty = new DifficultyCounts(
                Easy: completed.Count(t => t.Difficulty == TaskDifficulty.Easy),
                Medium: completed.Count(t => t.Difficulty == TaskDifficulty.Medium),
                Hard: completed.Count(t => t.Difficulty == TaskDifficulty.Hard)),
            FocusSeconds = focusedMs / 1000,
            Activity = completed.GroupBy(t => UserTime.Day(t.CompletedAt!.Value)).OrderBy(g => g.Key)
                .Select(g => new DailyActivity(g.Key, g.Count())).ToList()
        };
    }
}
