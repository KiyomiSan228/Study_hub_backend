using Dapper;

namespace StudyHub_Project.Server.Data.Repositories;

public class FriendRepository(Database db)
{
    public Profile? Profile(Guid id) => db.Sql.QuerySingleOrDefault<Profile>("""
        select id, username, name from users where id = @id
        """, new { id }, db.Transaction);

    public Profile? Search(string username) => db.Sql.QuerySingleOrDefault<Profile>("""
        select id, username, name from users where lower(username) = lower(@username)
        """, new { username }, db.Transaction);

    public Friendship? Between(Guid a, Guid b) => db.Sql.QuerySingleOrDefault<Friendship>("""
        select sender_id as sender, receiver_id as recipient, accepted_at is not null as accepted
        from friendships
        where (sender_id = @a and receiver_id = @b) or (sender_id = @b and receiver_id = @a)
        """, new { a, b }, db.Transaction);

    public List<Profile> List(Guid user, bool accepted, bool incoming = false) =>
        db.Sql.Query<Profile>("""
            select u.id, u.username, u.name
            from friendships f
            join users u on u.id = case when f.sender_id = @user then f.receiver_id else f.sender_id end
            where (f.sender_id = @user or f.receiver_id = @user)
              and (f.accepted_at is not null) = @accepted
              and (@accepted or (f.receiver_id = @user) = @incoming)
            order by f.id
            """, new { user, accepted, incoming }, db.Transaction).AsList();

    public int Count(Guid user) => db.Sql.ExecuteScalar<int>("""
        select count(*) from friendships
        where (sender_id = @user or receiver_id = @user) and accepted_at is not null
        """, new { user }, db.Transaction);

    public void Request(Guid sender, Guid recipient) => db.Sql.Execute("""
        insert into friendships (sender_id, receiver_id) values (@sender, @recipient)
        """, new { sender, recipient }, db.Transaction);

    public void Accept(Guid sender, Guid recipient) => db.Sql.Execute("""
        update friendships set accepted_at = now()
        where sender_id = @sender and receiver_id = @recipient
        """, new { sender, recipient }, db.Transaction);

    public void Remove(Friendship link) => db.Sql.Execute("""
        delete from friendships where sender_id = @sender and receiver_id = @recipient
        """, link, db.Transaction);

    public IEnumerable<Guid> Contacts(Guid user) => db.Sql.Query<Guid>("""
        select case when sender_id = @user then receiver_id else sender_id end
        from friendships
        where sender_id = @user or receiver_id = @user
        """, new { user }, db.Transaction);
}
