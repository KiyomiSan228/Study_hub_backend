using Dapper;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class FocusSessionRepository(Database db, TimeProvider clock) : IFocusSessionRepository
{
    public IReadOnlyList<FocusSession> List(Guid userId) => Read(userId);
    public FocusSession? Active(Guid userId) => Read(userId, activeOnly: true).SingleOrDefault();
    public FocusSession? Find(Guid userId, long id) => Read(userId, id).SingleOrDefault();

    // Одна выборка на всех участников вместо отдельного запроса для каждого.
    public IReadOnlyList<FocusSession> ActiveInRoom(long roomId)
    {
        var sessions = db.Sql.Query<FocusSession>("""
            select id, user_id, room_id, planned_seconds, started_at, ended_at, status_id as status
            from focus_sessions
            where room_id = @roomid and status_id = 1
            """, new { roomId }, db.Transaction).AsList();
        return WithPauses(sessions);
    }

    private List<FocusSession> Read(Guid userId, long? id = null, bool activeOnly = false)
    {
        var sessions = db.Sql.Query<FocusSession>("""
            select id, user_id, room_id, planned_seconds, started_at, ended_at, status_id as status
            from focus_sessions
            where user_id = @userid and (id = @id or @id is null)
              and (not @activeonly or status_id = 1)
            order by id desc
            """, new { userId, id, activeOnly }, db.Transaction).AsList();

        return WithPauses(sessions);
    }

    private List<FocusSession> WithPauses(List<FocusSession> sessions)
    {
        if (sessions.Count == 0) return sessions;
        var byId = sessions.ToDictionary(s => s.Id);
        var pauses = db.Sql.Query<FocusPause>("""
            select session_id, started_at as paused_at, ended_at as resumed_at
            from focus_pauses
            where session_id = any(@ids)
            order by session_id, started_at, id
            """, new { ids = byId.Keys.ToArray() }, db.Transaction);
        foreach (var pause in pauses) byId[pause.SessionId].Pauses.Add(pause);
        return sessions;
    }

    // Во время открытой паузы дедлайна нет. Закрытые паузы сдвигают его вперёд.
    public IReadOnlyList<Guid> DueUsers() => db.Sql.Query<Guid>("""
        select s.user_id
        from focus_sessions s
        left join focus_pauses p on p.session_id = s.id
        where s.status_id = 1
        group by s.id
        having count(p.id) = count(p.ended_at)
           and s.started_at + make_interval(secs => s.planned_seconds)
               + coalesce(sum(p.ended_at - p.started_at), interval '0') <= @now
        """, new { now = clock.GetUtcNow() }, db.Transaction).AsList();

    public void Add(FocusSession session)
    {
        session.Id = db.Sql.QuerySingle<long>("""
            insert into focus_sessions (user_id, room_id, planned_seconds, started_at)
            values (@userid, @roomid, @plannedseconds, @startedat)
            returning id
            """, session, db.Transaction);
    }

    public void Pause(FocusPause pause) => db.Sql.Execute("""
        insert into focus_pauses (session_id, started_at)
        values (@sessionid, @pausedat)
        """, pause, db.Transaction);

    public void Resume(FocusPause pause) => db.Sql.Execute("""
        update focus_pauses set ended_at = @resumedat
        where session_id = @sessionid and ended_at is null
        """, pause, db.Transaction);

    public void Finish(FocusSession session) => db.Sql.Execute("""
        update focus_sessions set ended_at = @endedat, status_id = @status
        where user_id = @userid and id = @id
        """, session, db.Transaction);
}
