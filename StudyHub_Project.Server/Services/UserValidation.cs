using System.Net.Mail;
using System.Text.RegularExpressions;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Services;

public class UserValidation(IUserRepository users, CommunityState community)
{
    public static string Email(string value)
    {
        var email = value.Trim().ToLowerInvariant();
        if (!MailAddress.TryCreate(email, out var address) || address.Address != email ||
            !address.Host.Contains('.') || address.Host.EndsWith('.'))
            throw new ApiException(400, "Укажите корректный e-mail");
        return email;
    }

    public static string Phone(string phone)
    {
        if (!Regex.IsMatch(phone, @"^\+7[0-9]{10}\z"))
            throw new ApiException(400, "Укажите номер в формате +7XXXXXXXXXX");
        return phone;
    }

    public static void Password(string password)
    {
        if (password.Length < 8 || !password.Any(char.IsLetter) || !password.Any(char.IsAsciiDigit))
            throw new ApiException(400, "Пароль должен содержать минимум 8 символов, буквы и цифры");
    }

    public void Profile(Guid? id, string name, string username, string email, string phone)
    {
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(username))
            throw new ApiException(400, "Заполните все поля");
        if (name.Length > 50) throw new ApiException(400, "Имя слишком длинное");
        if (!Regex.IsMatch(username, @"^[A-Za-z0-9_]{3,30}\z"))
            throw new ApiException(400, "Укажите юзернейм из 3–30 латинских букв, цифр или знаков подчёркивания");
        if (community.Profiles.Values.Any(p => p.Id != id &&
            p.Username.Equals(username, StringComparison.OrdinalIgnoreCase)))
            throw new ApiException(409, "Этот юзернейм уже используется");
        if (users.ByLogin(email) is { } emailOwner && emailOwner.Id != id)
            throw new ApiException(409, "Этот e-mail уже используется");
        if (users.ByLogin(phone) is { } phoneOwner && phoneOwner.Id != id)
            throw new ApiException(409, "Этот номер уже используется");
    }
}
