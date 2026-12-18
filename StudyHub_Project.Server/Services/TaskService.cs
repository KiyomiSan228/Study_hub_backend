using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Tasks;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class TaskService(ITaskRepository tasks, CampfireService campfire, TimeProvider clock)
{
    private DateOnly Today => UserTime.Day(clock.GetUtcNow());

    public IReadOnlyList<StudyTask> List(Guid userId, DateOnly? date, StudyTaskStatus? status,
        TaskDifficulty? difficulty, string? range, string? sort)
    {
        // Без даты возвращаем всю историю. При выборе недели дата задаёт любой день этой недели.
        var today = Today;
        IEnumerable<StudyTask> result;
        switch (range)
        {
            case null:
                result = tasks.List(userId, date);
                break;
            case "today":
                result = tasks.List(userId, today);
                break;
            case "week":
                var selected = date ?? today;
                var daysSinceMonday = ((int)selected.DayOfWeek + 6) % 7;
                var monday = selected.DayNumber - daysSinceMonday;
                result = tasks.List(userId).Where(t => t.Date.DayNumber >= monday && t.Date.DayNumber < monday + 7);
                break;
            case "overdue":
                result = tasks.List(userId).Where(t => t.Status == StudyTaskStatus.Active && t.Date < today);
                break;
            default:
                throw new ApiException(400, "Неизвестный срок задачи");
        }

        if (status.HasValue) result = result.Where(t => t.Status == status);
        if (difficulty.HasValue) result = result.Where(t => t.Difficulty == difficulty);
        return sort switch
        {
            null => result.ToList(),
            "difficulty" => result.OrderBy(t => t.Difficulty).ToList(),
            "status" => result.OrderBy(t => t.Status).ToList(),
            _ => throw new ApiException(400, "Неизвестный порядок сортировки задач")
        };
    }

    public StudyTask Create(Guid userId, CreateTaskRequest input)
    {
        Validate(input.Title, input.Difficulty);
        if (input.Date == default) throw new ApiException(400, "Выберите дату");
        if (input.Date < Today)
            throw new ApiException(400, "Нельзя добавить задачу на прошедший день");

        var task = new StudyTask
        {
            UserId = userId, Title = input.Title.Trim(), Description = input.Description?.Trim(),
            Date = input.Date, Difficulty = input.Difficulty!.Value,
            Status = StudyTaskStatus.Active, CreatedAt = clock.GetUtcNow()
        };
        tasks.Add(task);
        return task;
    }

    public StudyTask Update(Guid userId, long id, UpdateTaskRequest input)
    {
        var task = Active(userId, id, "Отмеченную задачу нельзя изменить");
        Validate(input.Title, input.Difficulty);
        if (input.Date == default) throw new ApiException(400, "Выберите дату");
        if (input.Date != task.Date && input.Date < Today)
            throw new ApiException(400, "Нельзя перенести задачу на прошедший день");

        task.Title = input.Title.Trim();
        task.Description = input.Description?.Trim();
        task.Date = input.Date;
        task.Difficulty = input.Difficulty!.Value;
        tasks.Update(task);
        return task;
    }

    public void Delete(Guid userId, long id)
    {
        Active(userId, id, "Отмеченную задачу удалить нельзя", "Задача уже удалена");
        tasks.Delete(userId, id);
    }

    public CompleteTaskResponse Complete(Guid userId, long id)
    {
        var task = Active(userId, id, AlreadyMarked);
        task.Status = StudyTaskStatus.Completed;
        task.CompletedAt = clock.GetUtcNow();
        tasks.Update(task);

        var reward = campfire.AddLogs(userId, task.LogReward);
        return new CompleteTaskResponse { Task = task, Campfire = reward.Fire, LogsAdded = reward.Added };
    }

    public StudyTask Fail(Guid userId, long id)
    {
        var task = Active(userId, id, AlreadyMarked);
        task.Status = StudyTaskStatus.Failed;
        task.CompletedAt = clock.GetUtcNow();
        tasks.Update(task);
        return task;
    }

    private const string AlreadyMarked = "Задача уже отмечена, изменить её нельзя";

    private StudyTask Active(Guid userId, long id, string marked, string missing = "Задача не найдена или удалена")
    {
        var task = tasks.Find(userId, id) ?? throw new ApiException(404, missing);
        if (task.Status != StudyTaskStatus.Active) throw new ApiException(409, marked);
        return task;
    }

    private static void Validate(string title, TaskDifficulty? difficulty)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ApiException(400, "Введите название задачи");
        if (title.Length > 200) throw new ApiException(400, "Название слишком длинное");
        if (!difficulty.HasValue || !Enum.IsDefined(difficulty.Value))
            throw new ApiException(400, "Выберите уровень сложности");
    }
}
