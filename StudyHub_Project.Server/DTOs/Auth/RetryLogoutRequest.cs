namespace StudyHub_Project.Server.DTOs.Auth;

public record RetryLogoutRequest(long? SessionId, Guid? MembershipId, DateTimeOffset EndedAt);
