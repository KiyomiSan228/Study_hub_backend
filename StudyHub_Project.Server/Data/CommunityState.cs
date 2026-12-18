namespace StudyHub_Project.Server.Data;

// Профили, дружба и комнаты хранятся в памяти до остановки сервера.
public class CommunityState
{
    public Dictionary<Guid, Profile> Profiles { get; } = new();
    public List<Friendship> Friendships { get; } = new();
    public Dictionary<Guid, Room> Rooms { get; } = new();
    public Dictionary<long, Guid> SessionRooms { get; } = new();
    public Dictionary<Guid, DateTimeOffset> LastCreated { get; } = new();
    public Dictionary<Guid, DateTimeOffset> LastMessage { get; } = new();
    public Dictionary<Guid, string> Notices { get; } = new();

    // Для уже открытых приглашений сохраняем причину исчезновения комнаты ещё на сутки.
    public Dictionary<Guid, Invitation> ClosedInvitations { get; } = new();

    public Room? Current(Guid userId) => Rooms.Values.SingleOrDefault(r => r.Members.ContainsKey(userId));

    public Friendship? Between(Guid a, Guid b) => Friendships.SingleOrDefault(f =>
        (f.Sender == a && f.Recipient == b) || (f.Sender == b && f.Recipient == a));

    public void RemoveUser(Guid userId)
    {
        Profiles.Remove(userId);
        Friendships.RemoveAll(f => f.Sender == userId || f.Recipient == userId);
        LastCreated.Remove(userId);
        LastMessage.Remove(userId);
        Notices.Remove(userId);
        foreach (var invitation in ClosedInvitations.Values.Where(i => i.Sender == userId || i.Recipient == userId).ToList())
            ClosedInvitations.Remove(invitation.Id);
        foreach (var room in Rooms.Values)
        {
            room.Excluded.Remove(userId);
            room.LinkReaders.Remove(userId);
            foreach (var invite in room.CancelledInvitations.Where(i => i.Value == userId).ToList())
                room.CancelledInvitations.Remove(invite.Key);
            room.Messages.RemoveAll(m => m.Author == userId);
            room.Invitations.RemoveAll(i => i.Sender == userId || i.Recipient == userId);
        }
    }
}

public record Profile(Guid Id, string Username, string Name);
public record Friendship(Guid Sender, Guid Recipient, bool Accepted);
public record Invitation(Guid Id, Guid Sender, Guid Recipient, DateTimeOffset ExpiresAt);
public record ChatMessage(Guid Author, string Text, DateTimeOffset SentAt);

public class Member(DateTimeOffset joinedAt)
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTimeOffset JoinedAt { get; } = joinedAt;
    public DateTimeOffset LastAction { get; set; } = joinedAt;
}

public class Room
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Category { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsPrivate { get; set; }
    public int Capacity { get; set; }
    public Guid? OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? EmptySince { get; set; }
    public Dictionary<Guid, Member> Members { get; } = new();
    public HashSet<Guid> Excluded { get; } = new();

    // Только для следующего уведомления. Право входа и чтения проверяется отдельно.
    public HashSet<Guid> LinkReaders { get; } = new();
    public Dictionary<Guid, Guid> CancelledInvitations { get; } = new();
    public List<Invitation> Invitations { get; } = new();
    public List<ChatMessage> Messages { get; } = new();
}
