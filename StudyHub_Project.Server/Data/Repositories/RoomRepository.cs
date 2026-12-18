using Dapper;
using StudyHub_Project.Server.DTOs;

namespace StudyHub_Project.Server.Data.Repositories;

public class RoomRepository(Database db)
{
    // Переход затрагивает сразу две комнаты, их владельцев и таймеры.
    // Блокировка действует только до конца текущей транзакции.
    public void LockCommunity() =>
        db.Sql.Execute("select pg_advisory_xact_lock(1, 1)", transaction: db.Transaction);

    public List<Room> Catalog(Guid user) => db.Sql.Query<Room>("""
        select r.id, r.name, r.description, c.name as category, r.capacity,
               r.slug as address, r.created_at, r.owner_id,
               (select count(*) from room_members m where m.room_id = r.id) as occupied
        from rooms r
        join room_categories c on c.id = r.category_id
        where r.access_type_id = 1 and r.closed_at is null
          and not exists (select 1 from room_bans b where b.room_id = r.id and b.user_id = @user)
        order by r.id
        """, new { user }, db.Transaction).AsList();

    public Room? Find(long id)
    {
        using var rows = db.Sql.QueryMultiple("""
            select r.id, r.name, r.description, c.name as category,
                   r.access_type_id = 2 as is_private, r.capacity, r.slug as address,
                   r.created_at, r.owner_id
            from rooms r
            join room_categories c on c.id = r.category_id
            where r.id = @id and r.closed_at is null;

            select m.id, m.user_id, u.username, u.name, m.last_activity_at as last_action
            from room_members m
            join users u on u.id = m.user_id
            where m.room_id = @id
            order by m.joined_at, m.id;

            select user_id from room_bans where room_id = @id;

            select id, sender_id as sender, receiver_id as recipient, expires_at
            from room_invitations where room_id = @id;
            """, new { id }, db.Transaction);
        var room = rows.ReadSingleOrDefault<Room>();
        if (room == null) return null;
        room.Members = rows.Read<Member>().ToDictionary(m => m.UserId);
        room.Occupied = room.Members.Count;
        room.Excluded = rows.Read<Guid>().ToHashSet();
        room.Invitations = rows.Read<Invitation>().AsList();
        return room;
    }

    public long? CurrentId(Guid user) => db.Sql.QuerySingleOrDefault<long?>("""
        select room_id from room_members where user_id = @user
        """, new { user }, db.Transaction);

    public Room? Current(Guid user) => CurrentId(user) is long id ? Find(id) : null;

    public long? ByAddress(string address) => db.Sql.QuerySingleOrDefault<long?>("""
        select id from rooms where lower(slug) = lower(@address) and closed_at is null
        """, new { address }, db.Transaction);

    public bool CreatedRecently(Guid user, DateTimeOffset since) => db.Sql.ExecuteScalar<bool>("""
        select exists (select 1 from rooms where creator_id = @user and created_at > @since)
        """, new { user, since }, db.Transaction);

    public void Add(Room room, Guid creator)
    {
        room.Id = db.Sql.QuerySingle<long>("""
            insert into rooms (creator_id, name, description, category_id, access_type_id,
                               capacity, slug, created_at)
            values (@creator, @name, @description,
                    (select id from room_categories where name = @category),
                    @access, @capacity, @address, @createdat)
            returning id
            """, new { creator, room.Name, room.Description, room.Category,
                access = room.IsPrivate ? 2 : 1, room.Capacity, room.Address, room.CreatedAt }, db.Transaction);
    }

    public void Update(Room room) => db.Sql.Execute("""
        update rooms set access_type_id = @access, capacity = @capacity, slug = @address
        where id = @id
        """, new { room.Id, access = room.IsPrivate ? 2 : 1, room.Capacity, room.Address }, db.Transaction);

    // Сохраняем номер использованного приглашения, чтобы при повторном
    // открытии после исключения показать адресату причину отказа.
    public void Join(long id, Guid user, DateTimeOffset now) => db.Sql.Execute("""
        insert into room_members (room_id, user_id, joined_at, last_activity_at)
        values (@id, @user, @now, @now);

        update rooms set owner_id = coalesce(owner_id, @user), empty_since = null
        where id = @id;

        update room_invitations set expires_at = @now
        where room_id = @id and receiver_id = @user and expires_at > @now;
        """, new { id, user, now }, db.Transaction);

    public void Leave(long id, Guid user, DateTimeOffset now) => db.Sql.Execute("""
        delete from room_members where room_id = @id and user_id = @user;

        update rooms
        set owner_id = (select user_id from room_members where room_id = @id order by joined_at, id limit 1),
            empty_since = case when not exists (select 1 from room_members where room_id = @id) then @now end
        where id = @id and owner_id = @user
        """, new { id, user, now }, db.Transaction);

    public void Transfer(long id, Guid target) => db.Sql.Execute("""
        update rooms set owner_id = @target where id = @id
        """, new { id, target }, db.Transaction);

    public void Exclude(long id, Guid target) => db.Sql.Execute("""
        insert into room_bans (room_id, user_id) values (@id, @target);

        delete from room_invitations
        where room_id = @id and sender_id = @target
        """, new { id, target }, db.Transaction);

    public void Touch(long id, Guid user, DateTimeOffset at) => db.Sql.Execute("""
        update room_members set last_activity_at = greatest(last_activity_at, @at)
        where room_id = @id and user_id = @user
        """, new { id, user, at = at.ToUniversalTime() }, db.Transaction);

    public bool SentRecently(Guid user, DateTimeOffset since) => db.Sql.ExecuteScalar<bool>("""
        select exists (select 1 from room_messages where user_id = @user and created_at > @since)
        """, new { user, since }, db.Transaction);

    public void Send(long id, Guid user, string text, DateTimeOffset now) => db.Sql.Execute("""
        insert into room_messages (room_id, user_id, body, created_at)
        values (@id, @user, @text, @now)
        """, new { id, user, text, now }, db.Transaction);

    public List<RoomMessage> Messages(long id) => db.Sql.Query<MessageRow>("""
        select u.id, u.username, u.name, m.body, m.created_at
        from room_messages m
        join users u on u.id = m.user_id
        where m.room_id = @id
        order by m.created_at, m.id
        """, new { id }, db.Transaction)
        .Select(m => new RoomMessage(new Profile(m.Id, m.Username, m.Name), m.Body, m.CreatedAt)).ToList();

    private class MessageRow
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = "";
        public string Name { get; set; } = "";
        public string Body { get; set; } = "";
        public DateTimeOffset CreatedAt { get; set; }
    }

    public Invitation Invite(long room, Guid sender, Guid recipient, DateTimeOffset now)
    {
        // У повторного приглашения после истечения срока должен быть новый id.
        return db.Sql.QuerySingle<Invitation>("""
            insert into room_invitations (room_id, sender_id, receiver_id, created_at, expires_at)
            values (@room, @sender, @recipient, @now, @expires)
            on conflict (room_id, receiver_id) do update
            set id = default, sender_id = excluded.sender_id,
                created_at = excluded.created_at, expires_at = excluded.expires_at
            where room_invitations.expires_at <= @now
            returning id, sender_id as sender, receiver_id as recipient, expires_at
            """, new { room, sender, recipient, now, expires = now.AddMinutes(10) }, db.Transaction);
    }

    public IEnumerable<long> InvitedRooms(Guid user, DateTimeOffset now) => db.Sql.Query<long>("""
        select i.room_id from room_invitations i
        join rooms r on r.id = i.room_id
        where i.receiver_id = @user and i.expires_at > @now and r.closed_at is null
        order by i.id
        """, new { user, now }, db.Transaction);

    public long? InvitationRoom(Guid user, long id) => db.Sql.QuerySingleOrDefault<long?>("""
        select room_id from room_invitations where receiver_id = @user and id = @id
        """, new { user, id }, db.Transaction);

    public void Decline(Guid user, long id) => db.Sql.Execute("""
        delete from room_invitations where receiver_id = @user and id = @id
        """, new { user, id }, db.Transaction);

    public IEnumerable<Guid> Inactive(DateTimeOffset before) => db.Sql.Query<Guid>("""
        select user_id from room_members where last_activity_at < @before
        order by last_activity_at, id
        """, new { before }, db.Transaction);

    public IEnumerable<long> Empty(DateTimeOffset before) => db.Sql.Query<long>("""
        select id from rooms where empty_since <= @before and closed_at is null
        """, new { before }, db.Transaction);

    public void Close(long id, DateTimeOffset now) => db.Sql.Execute("""
        update rooms set closed_at = @now where id = @id;
        delete from room_messages where room_id = @id
        """, new { id, now }, db.Transaction);

    public IEnumerable<long> Related(Guid user) => db.Sql.Query<long>("""
        select room_id from room_members where user_id = @user
        union
        select room_id from room_messages where user_id = @user
        union
        select room_id from room_invitations where sender_id = @user
        """, new { user }, db.Transaction);
}
