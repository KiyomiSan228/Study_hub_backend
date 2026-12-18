using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Services;

public class FriendService(CommunityState state, LiveUpdates updates)
{
    public FriendCard Search(Guid user, string? username)
    {
        var name = username?.Trim();
        if (name?.StartsWith('@') == true) name = name[1..];
        var profile = state.Profiles.Values.SingleOrDefault(p =>
            p.Username.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (profile == null) throw new ApiException(404, "Пользователь не найден");
        return Card(user, profile.Id);
    }

    public FriendCard Card(Guid user, Guid other)
    {
        if (!state.Profiles.TryGetValue(other, out var profile))
            throw new ApiException(404, "Пользователь не найден");
        var link = state.Between(user, other);
        string relation = other == user ? "self" : link == null ? "none" :
            link.Accepted ? "friends" : link.Sender == user ? "outgoing" : "incoming";
        return new FriendCard(profile.Id, profile.Username, profile.Name, relation);
    }

    public FriendLists Lists(Guid user)
    {
        var links = state.Friendships.Where(f => f.Sender == user || f.Recipient == user).ToList();
        return new FriendLists(
            Friends: links.Where(f => f.Accepted)
                .Select(f => state.Profiles[f.Sender == user ? f.Recipient : f.Sender]).ToList(),
            Incoming: links.Where(f => !f.Accepted && f.Recipient == user)
                .Select(f => state.Profiles[f.Sender]).ToList(),
            Outgoing: links.Where(f => !f.Accepted && f.Sender == user)
                .Select(f => state.Profiles[f.Recipient]).ToList());
    }

    public FriendCard Request(Guid user, Guid other)
    {
        if (user == other) throw new ApiException(400, "Нельзя добавить себя в друзья");
        if (!state.Profiles.ContainsKey(user) || !state.Profiles.ContainsKey(other))
            throw new ApiException(404, "Пользователь не найден");
        if (state.Between(user, other) is { } existing)
            throw new ApiException(409, existing.Accepted ? "Уже у вас в друзьях" : "Запрос уже существует");
        state.Friendships.Add(new Friendship(user, other, false));
        updates.ForUser(other);
        return Card(user, other);
    }

    public FriendCard Accept(Guid user, Guid other)
    {
        var link = state.Between(user, other);
        if (link == null || link.Accepted || link.Recipient != user)
            throw new ApiException(404, "Входящий запрос не найден");

        // Лимит проверяем у обоих именно при принятии. При отказе запрос остаётся.
        if (Count(user) >= 50 || Count(other) >= 50)
            throw new ApiException(409, "Не удалось принять запрос. Достигнут лимит в 50 друзей");

        state.Friendships.Remove(link);
        updates.ForUser(other);
        state.Friendships.Add(link with { Accepted = true });
        return Card(user, other);
    }

    private int Count(Guid user) =>
        state.Friendships.Count(f => f.Accepted && (f.Sender == user || f.Recipient == user));

    public void Remove(Guid user, Guid other, bool accepted)
    {
        var link = state.Between(user, other);
        if (link == null || link.Accepted != accepted)
            throw new ApiException(404, accepted ? "Друг не найден" : "Запрос не найден");
        state.Friendships.Remove(link);
        updates.ForUser(other);
    }
}
