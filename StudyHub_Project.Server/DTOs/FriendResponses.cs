using StudyHub_Project.Server.Data;

namespace StudyHub_Project.Server.DTOs;

public record FriendCard(Guid Id, string Username, string Name, string Relation);

public record FriendLists(List<Profile> Friends, List<Profile> Incoming, List<Profile> Outgoing);
