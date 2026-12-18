using Dapper;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class UserRepository(Database db) : IUserRepository
{
    public UserAccount? Find(Guid id) => db.Sql.QuerySingleOrDefault<UserAccount>("""
        select id, name, username, email, phone, password_hash
        from users
        where id = @id
        """, new { id }, db.Transaction);

    public UserAccount? ByLogin(string login) => db.Sql.QuerySingleOrDefault<UserAccount>("""
        select id, name, username, email, phone, password_hash
        from users
        where lower(email) = @login or phone = @login
        """, new { login }, db.Transaction);

    public bool UsernameTaken(Guid? id, string username) => db.Sql.ExecuteScalar<bool>("""
        select exists (
            select 1 from users
            where lower(username) = lower(@username) and id is distinct from @id
        )
        """, new { id, username }, db.Transaction);

    public void Add(UserAccount user) => db.Sql.Execute("""
        insert into users (id, name, username, email, phone, password_hash)
        values (@id, @name, @username, @email, @phone, @passwordhash)
        """, user, db.Transaction);

    public void Update(UserAccount user) => db.Sql.Execute("""
        update users
        set name = @name, username = @username, email = @email,
            phone = @phone, password_hash = @passwordhash
        where id = @id
        """, user, db.Transaction);

    public void Delete(Guid id) =>
        db.Sql.Execute("delete from users where id = @id", new { id }, db.Transaction);

    public void OpenSession(Guid id, string hash, DateTimeOffset expires) => db.Sql.Execute("""
        insert into auth_sessions (user_id, token_hash, expires_at)
        values (@id, @hash, @expires)
        """, new { id, hash, expires }, db.Transaction);

    public Guid? Authenticate(string hash, DateTimeOffset now) => db.Sql.QuerySingleOrDefault<Guid?>("""
        select user_id from auth_sessions
        where token_hash = @hash and revoked_at is null and expires_at > @now
        """, new { hash, now }, db.Transaction);

    public void Revoke(string hash, DateTimeOffset now) => db.Sql.Execute("""
        update auth_sessions set revoked_at = @now
        where token_hash = @hash and revoked_at is null
        """, new { hash, now }, db.Transaction);

    public IReadOnlyList<LoginAttempt> LastAttempts(Guid? id, string login)
    {
        // Почта и телефон одного пользователя имеют общий счётчик попыток.
        db.Sql.Execute("select pg_advisory_xact_lock(hashtextextended(@key, 1))",
            new { key = id?.ToString() ?? login }, db.Transaction);
        return db.Sql.Query<LoginAttempt>("""
            select user_id, login, success, attempted_at
            from login_attempts
            where user_id = @id or (@id is null and user_id is null and login = @login)
            order by attempted_at desc, id desc
            limit 5
            """, new { id, login }, db.Transaction).AsList();
    }

    public void ClearFailures(Guid? id, string login) => db.Sql.Execute("""
        delete from login_attempts
        where not success
          and (user_id = @id or (@id is null and user_id is null and login = @login))
        """, new { id, login }, db.Transaction);

    public void LogAttempt(LoginAttempt attempt) => db.Sql.Execute("""
        insert into login_attempts (user_id, login, success, attempted_at)
        values (@userid, @login, @success, @attemptedat)
        """, attempt, db.Transaction);
}
