using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class InMemoryTaskRepository(InMemoryDataStore store) : ITaskRepository
{
    public IReadOnlyList<StudyTask> List(Guid userId, DateOnly? date = null) =>
        store.Tasks.Values.Where(t => t.UserId == userId && (date == null || t.Date == date))
            .OrderBy(t => t.Date).ThenBy(t => t.Id).ToList();

    public StudyTask? Find(Guid userId, long id) =>
        store.Tasks.TryGetValue(id, out var task) && task.UserId == userId ? task : null;

    public void Add(StudyTask task)
    {
        task.Id = store.NextId++;
        store.Tasks.Add(task.Id, task);
    }

    public void Update(StudyTask task) => store.Tasks[task.Id] = task;
    public void Delete(Guid userId, long id)
    {
        if (Find(userId, id) != null) store.Tasks.Remove(id);
    }
}
