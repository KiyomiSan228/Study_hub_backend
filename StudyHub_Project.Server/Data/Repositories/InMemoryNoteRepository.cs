using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class InMemoryNoteRepository(InMemoryDataStore store) : INoteRepository
{
    public IReadOnlyList<Note> List(Guid userId) => store.Notes.Values.Where(n => n.UserId == userId)
        .OrderByDescending(n => n.UpdatedAt).ThenByDescending(n => n.Id).ToList();

    public void Add(Note note)
    {
        note.Id = store.NextId++;
        store.Notes.Add(note.Id, note);
    }

    public bool Update(Note note)
    {
        if (!store.Notes.TryGetValue(note.Id, out var current) || current.UserId != note.UserId)
            return false;
        note.CreatedAt = current.CreatedAt;
        store.Notes[note.Id] = note;
        return true;
    }

    public bool Delete(Guid userId, long id) =>
        store.Notes.TryGetValue(id, out var note) && note.UserId == userId && store.Notes.Remove(id);
}
