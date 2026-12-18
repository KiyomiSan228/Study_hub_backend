using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public interface ITaskRepository
{
    IReadOnlyList<StudyTask> List(Guid userId, DateOnly? date = null);
    StudyTask? Find(Guid userId, long id);
    void Add(StudyTask task);
    void Update(StudyTask task);
    void Delete(Guid userId, long id);
}
