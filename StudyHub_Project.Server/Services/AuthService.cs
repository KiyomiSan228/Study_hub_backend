using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using StudyHub_Project.Server.Authentication;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Auth;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class AuthService(IUserRepository users, ICampfireRepository fires, RoomRepository memberships,
    UserValidation validation, IPasswordHasher<UserAccount> hasher, TimeProvider clock,
    RoomService rooms, FocusService focus)
{
    public AuthResponse Register(RegisterRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.PasswordRepeat))
            throw new ApiException(400, "Заполните все поля");
        if (request.Password != request.PasswordRepeat) throw new ApiException(400, "Пароли не совпадают");
        UserValidation.Password(request.Password);
        var user = new UserAccount
        {
            Id = Guid.NewGuid(), Name = request.Name.Trim(), Username = request.Username,
            Phone = UserValidation.Phone(request.Phone), Email = UserValidation.Email(request.Email)
        };
        validation.Profile(null, user.Name, user.Username, user.Email, user.Phone);
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        users.Add(user);
        fires.Save(new Campfire { UserId = user.Id, UpdatedAt = clock.GetUtcNow() });
        return OpenSession(user);
    }

    public AuthResponse? Login(LoginRequest request, out bool locked)
    {
        var login = request.Login.Trim().ToLowerInvariant();
        var user = users.ByLogin(login);
        bool correctMethod = request.Method switch
        {
            LoginMethod.Email => login.Contains('@'),
            LoginMethod.Phone => login.StartsWith("+7"),
            _ => false
        };
        if (!correctMethod) user = null;

        var recent = users.LastAttempts(user?.Id, login);
        var now = clock.GetUtcNow();
        int failures = 0;
        foreach (var attempt in recent)
        {
            if (attempt.Success) break;
            failures++;
        }
        locked = failures == 5 && recent[0].AttemptedAt.AddMinutes(15) > now;
        if (locked) return null;

        if (failures == 5)
        {
            users.ClearFailures(user?.Id, login);
            failures = 0;
        }

        bool success = user != null && PasswordMatches(user, request.Password);
        users.LogAttempt(new LoginAttempt
        {
            UserId = user?.Id, Login = login, Success = success, AttemptedAt = now
        });
        if (!success)
        {
            locked = failures == 4;
            return null;
        }
        return OpenSession(user!);
    }

    // Повреждённый или чужой формат хеша не должен приводить к ошибке 500.
    public bool PasswordMatches(UserAccount user, string password)
    {
        try
        {
            return hasher.VerifyHashedPassword(user, user.PasswordHash, password) != PasswordVerificationResult.Failed;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private AuthResponse OpenSession(UserAccount user)
    {
        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        users.OpenSession(user.Id, BearerAuthenticationHandler.TokenHash(token), clock.GetUtcNow().AddDays(30));
        return new AuthResponse { Token = token, User = GetCurrentUser(user.Id) };
    }

    public UserResponse GetCurrentUser(Guid id)
    {
        var user = users.Find(id) ?? throw new ApiException(401, "Сессия недействительна");
        return new UserResponse
        {
            Id = id, Name = user.Name, Email = user.Email, Phone = user.Phone,
            Username = user.Username
        };
    }

    public void Logout(Guid userId, string tokenHash)
    {
        focus.Interrupt(userId);
        rooms.Depart(userId);
        users.Revoke(tokenHash, clock.GetUtcNow());
    }

    // Повтор после сбоя относится только к старому участию и старому таймеру.
    public void RetryLogout(Guid userId, RetryLogoutRequest request)
    {
        if (request.EndedAt == default || request.EndedAt > clock.GetUtcNow() ||
            (request.SessionId == null && request.MembershipId == null))
            throw new ApiException(400, "Укажите время выхода и идентификаторы прежней сессии или участия");
        var room = memberships.Current(userId);
        bool sameMember = room != null && room.Members[userId].Id == request.MembershipId;
        if (sameMember && room!.Members[userId].LastAction > request.EndedAt)
            throw new ApiException(409, "Участие в комнате уже изменилось");
        if (request.SessionId.HasValue)
            focus.Interrupt(userId, sessionId: request.SessionId, at: request.EndedAt);
        if (sameMember) rooms.Depart(userId, request.EndedAt);
    }
}
