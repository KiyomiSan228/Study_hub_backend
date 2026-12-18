using Dapper;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class CampfireRepository(Database db) : ICampfireRepository
{
    public Campfire? Find(Guid userId) => db.Sql.QuerySingleOrDefault<Campfire>("""
        select user_id, logs, logs_updated_at as updated_at
        from fires
        where user_id = @userid
        for update
        """, new { userId }, db.Transaction);

    public void Save(Campfire fire) => db.Sql.Execute("""
        insert into fires (user_id, logs, logs_updated_at)
        values (@userid, @logs, @updatedat)
        on conflict (user_id) do update
        set logs = excluded.logs, logs_updated_at = excluded.logs_updated_at
        """, fire, db.Transaction);
}
