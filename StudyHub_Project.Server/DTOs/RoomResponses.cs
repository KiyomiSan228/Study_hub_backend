using StudyHub_Project.Server.Data;

namespace StudyHub_Project.Server.DTOs;

public record RoomCard(Guid Id, string Name, string? Description, string Category,
    bool IsPrivate, int Capacity, int Occupied, DateTimeOffset CreatedAt, Guid? OwnerId);

public record RoomCatalog(int Page, int Total, List<RoomCard> Items);

public record RoomInvitation(Guid Id, DateTimeOffset ExpiresAt, Profile Sender,
    Guid RoomId, string Name, RoomCard Room, DateTimeOffset ServerTime);

public record RoomParticipant(Profile User, string Status, long? FocusedMs,
    DateTimeOffset? RunningSince, DateTimeOffset ServerTime);

public record RoomMessage(Profile Author, string Text, DateTimeOffset SentAt);

public record RoomView(RoomCard Room, Guid? MembershipId, string? Link,
    List<RoomParticipant> Participants, List<RoomMessage> Messages);

public record CurrentRoom(string? Notice, RoomView? Room);
