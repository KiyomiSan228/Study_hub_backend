using Dapper;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class NoteRepository(Database db) : INoteRepository
{
    public IReadOnlyList<Note> List(Guid userId) => db.Sql.Query<Note>("""
        select id, user_id, title, body as text, created_at, updated_at
        from notes
        where user_id = @userid
        order by updated_at desc, id desc
        """, new { userId }, db.Transaction).AsList();

    public void Add(Note note)
    {
        note.Id = db.Sql.QuerySingle<long>("""
            insert into notes (user_id, title, body, created_at, updated_at)
            values (@userid, @title, @text, @createdat, @updatedat)
            returning id
            """, note, db.Transaction);
    }

    public bool Update(Note note)
    {
        var created = db.Sql.QuerySingleOrDefault<DateTime?>("""
            update notes
            set title = @title, body = @text, updated_at = @updatedat
            where user_id = @userid and id = @id
            returning created_at
            """, note, db.Transaction);
        if (created == null) return false;
        note.CreatedAt = created.Value;
        return true;
    }

    public bool Delete(Guid userId, long id) => db.Sql.Execute("""
        delete from notes where user_id = @userid and id = @id
        """, new { userId, id }, db.Transaction) == 1;
}
