using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Services;

public class FriendService(FriendRepository friends, LiveUpdates updates)
{
    public FriendCard Search(Guid user, string? username)
    {
        var name = username?.Trim();
        if (name?.StartsWith('@') == true) name = name[1..];
        var profile = friends.Search(name ?? "");
        if (profile == null) throw new ApiException(404, "Пользователь не найден");
        return Card(user, profile.Id);
    }

    public FriendCard Card(Guid user, Guid other)
    {
        var profile = friends.Profile(other);
        if (profile == null)
            throw new ApiException(404, "Пользователь не найден");
        var link = friends.Between(user, other);
        string relation = other == user ? "self" : link == null ? "none" :
            link.Accepted ? "friends" : link.Sender == user ? "outgoing" : "incoming";
        return new FriendCard(profile.Id, profile.Username, profile.Name, relation);
    }

    public FriendLists Lists(Guid user) => new(
        Friends: friends.List(user, accepted: true),
        Incoming: friends.List(user, accepted: false, incoming: true),
        Outgoing: friends.List(user, accepted: false));

    public FriendCard Request(Guid user, Guid other)
    {
        if (user == other) throw new ApiException(400, "Нельзя добавить себя в друзья");
        if (friends.Profile(other) == null)
            throw new ApiException(404, "Пользователь не найден");
        if (friends.Between(user, other) is { } existing)
            throw new ApiException(409, existing.Accepted ? "Уже у вас в друзьях" : "Запрос уже существует");
        friends.Request(user, other);
        updates.ForUser(other);
        return Card(user, other);
    }

    public FriendCard Accept(Guid user, Guid other)
    {
        var link = friends.Between(user, other);
        if (link == null || link.Accepted || link.Recipient != user)
            throw new ApiException(404, "Входящий запрос не найден");

        // Лимит проверяем у обоих именно при принятии. При отказе запрос остаётся.
        if (friends.Count(user) >= 50 || friends.Count(other) >= 50)
            throw new ApiException(409, "Не удалось принять запрос. Достигнут лимит в 50 друзей");

        friends.Accept(other, user);
        updates.ForUser(other);
        return Card(user, other);
    }

    public void Remove(Guid user, Guid other, bool accepted)
    {
        var link = friends.Between(user, other);
        if (link == null || link.Accepted != accepted)
            throw new ApiException(404, accepted ? "Друг не найден" : "Запрос не найден");
        friends.Remove(link);
        updates.ForUser(other);
    }
}
