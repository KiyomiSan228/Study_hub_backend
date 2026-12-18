namespace StudyHub_Project.Server.DTOs.Auth;

public record RetryLogoutRequest(long? SessionId, long? MembershipId, DateTimeOffset EndedAt);
