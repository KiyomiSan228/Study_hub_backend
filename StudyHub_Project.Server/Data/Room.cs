namespace StudyHub_Project.Server.Data;

public record Profile(Guid Id, string Username, string Name);
public record Friendship(Guid Sender, Guid Recipient, bool Accepted);
public class Invitation
{
    public long Id { get; set; }
    public Guid Sender { get; set; }
    public Guid Recipient { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}

// Данные одной комнаты на момент запроса. Изменения сохраняет RoomRepository.
public class Room
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string? Description { get; set; }
    public string Category { get; set; } = "";
    public string Address { get; set; } = "";
    public bool IsPrivate { get; set; }
    public int Capacity { get; set; }
    public Guid? OwnerId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int Occupied { get; set; }
    public Dictionary<Guid, Member> Members { get; set; } = new();
    public HashSet<Guid> Excluded { get; set; } = new();
    public List<Invitation> Invitations { get; set; } = new();
}

public class Member
{
    public long Id { get; set; }
    public Guid UserId { get; set; }
    public string Username { get; set; } = "";
    public string Name { get; set; } = "";
    public DateTimeOffset LastAction { get; set; }
    public Profile Profile => new(UserId, Username, Name);
}
