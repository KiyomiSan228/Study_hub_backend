using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Notes;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class NoteService(INoteRepository notes, TimeProvider clock)
{
    public IReadOnlyList<Note> GetAll(Guid userId) => notes.List(userId);

    public Note Create(Guid userId, CreateNoteRequest input)
    {
        var note = Prepare(userId, input.Title, input.Text);
        note.CreatedAt = note.UpdatedAt;
        notes.Add(note);
        return note;
    }

    public Note Update(Guid userId, long id, UpdateNoteRequest input)
    {
        var note = Prepare(userId, input.Title, input.Text);
        note.Id = id;
        if (!notes.Update(note)) throw new ApiException(404, "Запись не найдена или удалена");
        return note;
    }

    public void Delete(Guid userId, long id)
    {
        if (!notes.Delete(userId, id)) throw new ApiException(404, "Запись уже удалена");
    }

    private Note Prepare(Guid userId, string title, string text)
    {
        if (string.IsNullOrWhiteSpace(title)) throw new ApiException(400, "Введите заголовок");
        if (string.IsNullOrWhiteSpace(text)) throw new ApiException(400, "Запись не может быть пустой");
        if (title.Length > 200 || text.Length > 5000) throw new ApiException(400, "Запись слишком длинная");

        return new Note
        {
            UserId = userId, Title = title.Trim(), Text = text.Trim(),
            UpdatedAt = clock.GetUtcNow()
        };
    }
}
