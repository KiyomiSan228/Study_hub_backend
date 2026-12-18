using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public interface INoteRepository
{
    IReadOnlyList<Note> List(Guid userId);
    void Add(Note note);
    bool Update(Note note);
    bool Delete(Guid userId, long id);
}
