using Dapper;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class TaskRepository(Database db) : ITaskRepository
{
    public IReadOnlyList<StudyTask> List(Guid userId, DateOnly? date = null) =>
        db.Sql.Query<StudyTask>("""
            select id, user_id, title, description, date, created_at, completed_at,
                   difficulty_id as difficulty, status_id as status
            from tasks
            where user_id = @userid and (date = @date or @date is null)
            order by date, id
            """, new { userId, date }, db.Transaction).AsList();

    // До конца транзакции только этот запрос может изменить выбранную задачу.
    public StudyTask? Find(Guid userId, long id) => db.Sql.QuerySingleOrDefault<StudyTask>("""
        select id, user_id, title, description, date, created_at, completed_at,
               difficulty_id as difficulty, status_id as status
        from tasks
        where user_id = @userid and id = @id
        for update
        """, new { userId, id }, db.Transaction);

    public void Add(StudyTask task)
    {
        task.Id = db.Sql.QuerySingle<long>("""
            insert into tasks (user_id, title, description, date, difficulty_id, created_at)
            values (@userid, @title, @description, @date, @difficulty, @createdat)
            returning id
            """, task, db.Transaction);
    }

    public void Update(StudyTask task) => db.Sql.Execute("""
        update tasks
        set title = @title, description = @description, date = @date,
            difficulty_id = @difficulty, status_id = @status, completed_at = @completedat
        where user_id = @userid and id = @id
        """, task, db.Transaction);

    public void Delete(Guid userId, long id) => db.Sql.Execute("""
        delete from tasks where user_id = @userid and id = @id
        """, new { userId, id }, db.Transaction);
}
