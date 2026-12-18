using Microsoft.AspNetCore.Identity;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Auth;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class AccountService(IUserRepository users, IPasswordHasher<UserAccount> hasher,
    UserValidation validation, FriendRepository friends, RoomService rooms, AuthService auth,
    RoomRepository memberships, LiveUpdates updates)
{
    public UserResponse UpdateAccount(Guid userId, UpdateAccountRequest input)
    {
        var user = Required(userId);
        var name = input.Name.Trim();
        var email = UserValidation.Email(input.Email);
        var phone = UserValidation.Phone(input.Phone);
        if (email != user.Email || phone != user.Phone) CheckPassword(user, input.CurrentPassword);

        var username = input.Username ?? user.Username;
        validation.Profile(userId, name, username, email, phone);
        user.Name = name;
        user.Username = username;
        user.Email = email;
        user.Phone = phone;
        users.Update(user);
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
        NotifyContacts(userId);
        rooms.Depart(userId);
        users.Delete(userId);
    }

    private void NotifyContacts(Guid userId)
    {
        foreach (var id in friends.Contacts(userId)) updates.ForUser(id);
        foreach (var id in memberships.Related(userId))
            if (memberships.Find(id) is { } room) updates.ForRoom(room);
    }

    private UserAccount Required(Guid id) =>
        users.Find(id) ?? throw new ApiException(401, "Сессия недействительна");

    private void CheckPassword(UserAccount user, string? password)
    {
        if (string.IsNullOrEmpty(password) ||
            !auth.PasswordMatches(user, password))
            throw new ApiException(400, "Неверный пароль");
    }
}
