using Microsoft.AspNetCore.Identity;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Auth;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class AccountService(IUserRepository users, IPasswordHasher<UserAccount> hasher,
    UserValidation validation, CommunityState community, RoomService rooms, AuthService auth,
    IFocusSessionRepository sessions, LiveUpdates updates)
{
    public UserResponse UpdateAccount(Guid userId, UpdateAccountRequest input)
    {
        var user = Required(userId);
        var name = input.Name.Trim();
        var email = UserValidation.Email(input.Email);
        var phone = UserValidation.Phone(input.Phone);
        if (email != user.Email || phone != user.Phone) CheckPassword(user, input.CurrentPassword);

        var username = input.Username ?? community.Profiles.GetValueOrDefault(userId)?.Username ?? user.Username;
        validation.Profile(userId, name, username, email, phone);
        user.Name = name;
        user.Username = username;
        user.Email = email;
        user.Phone = phone;
        users.Update(user);
        community.Profiles[userId] = new Profile(userId, user.Username, user.Name);
        NotifyContacts(userId);
        return auth.GetCurrentUser(userId);
    }

    public void ChangePassword(Guid userId, ChangePasswordRequest input)
    {
        var user = Required(userId);
        CheckPassword(user, input.CurrentPassword);
        UserValidation.Password(input.NewPassword);
        user.PasswordHash = hasher.HashPassword(user, input.NewPassword);
        users.Update(user);
    }

    public void DeleteAccount(Guid userId, DeleteAccountRequest input)
    {
        CheckPassword(Required(userId), input.Password);
        var history = sessions.List(userId);
        rooms.Depart(userId);
        users.Delete(userId);
        foreach (var session in history) community.SessionRooms.Remove(session.Id);
        NotifyContacts(userId);
        community.RemoveUser(userId);
    }

    private void NotifyContacts(Guid userId)
    {
        foreach (var link in community.Friendships)
        {
            if (link.Sender == userId) updates.ForUser(link.Recipient);
            if (link.Recipient == userId) updates.ForUser(link.Sender);
        }
        foreach (var room in community.Rooms.Values)
        {
            if (room.Members.ContainsKey(userId) || room.Messages.Any(m => m.Author == userId))
                updates.ForRoom(room);
            foreach (var invite in room.Invitations.Where(i => i.Sender == userId))
                updates.ForUser(invite.Recipient);
        }
    }

    private UserAccount Required(Guid id) =>
        users.Find(id) ?? throw new ApiException(401, "Сессия недействительна");

    private void CheckPassword(UserAccount user, string? password)
    {
        if (string.IsNullOrEmpty(password) ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
            throw new ApiException(400, "Неверный пароль");
    }
}
