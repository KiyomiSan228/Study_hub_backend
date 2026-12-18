using System.Security.Cryptography;
using System.Text.RegularExpressions;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Services;

public class RoomService(RoomRepository rooms, FriendRepository friends,
    FocusService focus, TimeProvider clock,
    IConfiguration config, LiveUpdates updates)
{
    private static readonly string[] Categories = ["ИТ", "Химбио", "Языки", "Другое"];
    private DateTimeOffset Now => clock.GetUtcNow();
    private const string Excluded = "Владелец исключил вас из комнаты";
    private const string Closed = "Комната завершила работу";
    private const string InvalidInvite = "Приглашение больше недействительно";
    private const string BadLink = "По этой ссылке комната недоступна";
    private string LinkBase
    {
        get
        {
            var defaultUrl = config["DOTNET_RUNNING_IN_CONTAINER"] == "true"
                ? "http://localhost:3000" : "http://localhost:5173";
            return (config["FrontendUrl"] ?? defaultUrl).TrimEnd('/') + "/rooms/";
        }
    }

    public RoomCatalog Search(Guid user, string? query, string? category, bool available, string sort, int page)
    {
        if (page is < 1 or > 100000000) throw new ApiException(400, "Неверная страница");
        IEnumerable<Room> catalog = rooms.Catalog(user);
        if (!string.IsNullOrWhiteSpace(query))
            catalog = catalog.Where(r => r.Name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || r.Address.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(category)) catalog = catalog.Where(r => r.Category == category);
        if (available) catalog = catalog.Where(r => r.Occupied < r.Capacity);
        catalog = sort switch
        {
            "newest" => catalog.OrderByDescending(r => r.CreatedAt),
            "oldest" => catalog.OrderBy(r => r.CreatedAt),
            "fullest" => catalog.OrderByDescending(r => (double)r.Occupied / r.Capacity),
            "emptiest" => catalog.OrderBy(r => (double)r.Occupied / r.Capacity),
            _ => throw new ApiException(400, "Неверная сортировка")
        };
        var items = catalog.Skip((page - 1) * 20).Take(20).Select(Summary).ToList();
        return new RoomCatalog(page, catalog.Count(), items);
    }

    private static RoomCard Summary(Room room) =>
        new(room.Id, room.Name, room.Description, room.Category, room.IsPrivate,
            room.Capacity, room.Occupied, room.CreatedAt, room.OwnerId);

    private Room Required(Guid user, long id)
    {
        var room = rooms.Find(id) ?? throw new ApiException(404, Closed);
        if (room.Excluded.Contains(user)) throw new ApiException(403, Excluded);
        return room;
    }

    private Room Owned(Guid user, long id)
    {
        var room = Required(user, id);
        if (room.OwnerId != user) throw new ApiException(403, "Только владелец может управлять комнатой");
        return room;
    }

    private void Configure(Room room, RoomSettings input)
    {
        if (input.IsPrivate == null) throw new ApiException(400, "Укажите тип доступа");
        if (input.Capacity is < 2 or > 50 || input.Capacity < room.Members.Count)
            throw new ApiException(400, "Вместимость от 2 до 50 и не меньше числа участников");

        string address;
        if (input.IsPrivate.Value)
            address = room.IsPrivate ? room.Address : Convert.ToHexString(RandomNumberGenerator.GetBytes(24));
        else
        {
            address = input.Address ?? (room.IsPrivate ? "" : room.Address);
            if (!Regex.IsMatch(address, @"^[A-Za-z0-9-]{3,30}\z"))
                throw new ApiException(400, "Адрес должен содержать 3–30 латинских букв, цифр или дефисов");
            if (rooms.ByAddress(address) is long existing && existing != room.Id)
                throw new ApiException(409, "Этот адрес комнаты уже используется");
        }
        room.Capacity = input.Capacity;
        room.IsPrivate = input.IsPrivate.Value;
        room.Address = address;
    }

    public RoomView Create(Guid user, RoomInput input)
    {
        if (rooms.Current(user)?.OwnerId == user) throw new ApiException(409, "У вас уже есть активная комната");
        if (rooms.CreatedRecently(user, Now.AddMinutes(-1)))
            throw new ApiException(429, "Создать комнату можно раз в минуту");
        if (!Categories.Contains(input.Category)) throw new ApiException(400, "Выберите категорию");
        var room = new Room
        {
            Name = input.Name.Trim(),
            Description = input.Description?.Trim(),
            Category = input.Category,
            CreatedAt = Now
        };
        Configure(room, input);
        rooms.Add(room, user);
        return Enter(user, room, input.PreviousMembershipId);
    }

    public RoomView Update(Guid user, long id, RoomSettings input)
    {
        var room = Owned(user, id);
        // При смене типа доступа карточка может появиться в каталоге или исчезнуть из него.
        var participants = Participants(room);
        bool wasPublic = !room.IsPrivate;
        Configure(room, input);
        rooms.Update(room);
        updates.ForRoom(room, wasPublic);
        return BuildView(user, room, participants);
    }

    public CurrentRoom Current(Guid user)
    {
        var room = rooms.Current(user);
        var notice = updates.ReadNotice(user);
        return new CurrentRoom(notice, room == null ? null : BuildView(user, room));
    }

    private Room FindByLink(string url)
    {
        if (!url.StartsWith(LinkBase, StringComparison.OrdinalIgnoreCase)
            || !Regex.IsMatch(url[LinkBase.Length..], @"^[a-zA-Z0-9-]+\z"))
            throw new ApiException(400, "Вставьте ссылку на комнату StudyHub");

        var address = url[LinkBase.Length..];
        return rooms.ByAddress(address) is long id ? rooms.Find(id)! : throw new ApiException(404, BadLink);
    }

    public RoomView OpenLink(Guid user, string url)
    {
        var room = FindByLink(url);
        if (room.Excluded.Contains(user)) throw new ApiException(403, Excluded);
        if (room.IsPrivate && !room.Members.ContainsKey(user))
            updates.WatchLink(room.Id, user);
        return BuildView(user, room);
    }

    // Просмотр даёт только данные для текущего запроса. Для вступления проверяем основание заново.
    private void CheckAccess(Room room, Guid user, RoomAccess? access)
    {
        if (access?.InvitationId is long invitationId)
        {
            if (access.Url != null) throw new ApiException(400, "Выберите один способ входа");
            RequireInvitation(room, user, invitationId);
        }
        else if (access?.Url != null)
        {
            if (FindByLink(access.Url).Id != room.Id) throw new ApiException(404, BadLink);
        }
        else if (room.IsPrivate && !room.Members.ContainsKey(user))
            throw new ApiException(403, "Для входа нужна действующая ссылка или приглашение");
    }

    public RoomView View(Guid user, long id)
    {
        var room = Required(user, id);
        CheckAccess(room, user, null);
        return BuildView(user, room);
    }

    private List<RoomParticipant> Participants(Room room)
    {
        var active = focus.ActiveInRoom(room.Id);
        var participants = new List<RoomParticipant>();
        foreach (var member in room.Members.Values)
        {
            if (active.TryGetValue(member.UserId, out var session))
            {
                string status = session.RunningSince == null ? "paused" : "running";
                participants.Add(new RoomParticipant(member.Profile, status, session.FocusedMs, session.RunningSince, Now));
            }
            else participants.Add(new RoomParticipant(member.Profile, "idle", null, null, Now));
        }
        return participants;
    }

    private RoomView BuildView(Guid user, Room room, List<RoomParticipant>? participants = null)
    {
        bool joined = room.Members.TryGetValue(user, out var membership);
        participants ??= joined ? Participants(room) : new List<RoomParticipant>();
        var messages = rooms.Messages(room.Id);
        return new RoomView(Summary(room), membership?.Id, joined ? LinkBase + room.Address : null,
            participants, messages);
    }

    public RoomView Join(Guid user, long id, long? previousMembershipId, RoomAccess? access)
    {
        var room = Required(user, id);
        if (room.Members.ContainsKey(user)) return BuildView(user, room);
        CheckAccess(room, user, access);
        return Enter(user, room, previousMembershipId);
    }

    private RoomView Enter(Guid user, Room room, long? previousMembershipId)
    {
        if (room.Members.Count >= room.Capacity) throw new ApiException(409, "В комнате нет свободных мест");
        var previous = rooms.Current(user);
        if (previous?.Members[user].Id != previousMembershipId)
            throw new ApiException(409, "Подтвердите переход из текущей комнаты");
        Depart(user);
        rooms.Join(room.Id, user, Now);
        var joined = Required(user, room.Id);
        updates.ForRoom(joined);
        return BuildView(user, joined);
    }

    public void Leave(Guid user, long id)
    {
        if (!Required(user, id).Members.ContainsKey(user)) throw new ApiException(409, "Вы не участник комнаты");
        Depart(user);
    }

    public void Depart(Guid user, DateTimeOffset? at = null)
    {
        var room = rooms.Current(user);
        if (room == null) return;
        focus.Interrupt(user, room.Id, at: at);
        updates.ForRoom(room);
        rooms.Leave(room.Id, user, at?.ToUniversalTime() ?? Now);
    }

    public void Moderate(Guid user, long id, Guid target, bool exclude)
    {
        var room = Owned(user, id);
        if (user == target || !room.Members.ContainsKey(target))
            throw new ApiException(409, "Выберите другого участника комнаты");
        if (!exclude)
        {
            rooms.Transfer(id, target);
            updates.ForMembers(room);
            return;
        }
        Depart(target);
        rooms.Exclude(id, target);
        updates.Notify(target, Excluded);
    }

    public RoomMessage Send(Guid user, long id, string text)
    {
        var room = Required(user, id);
        if (!room.Members.TryGetValue(user, out var member))
            throw new ApiException(403, "Отправлять сообщения могут только участники");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000)
            throw new ApiException(400, "Введите сообщение длиной до 1000 символов");
        var now = Now;
        if (rooms.SentRecently(user, now.AddSeconds(-5)))
            throw new ApiException(429, "Можно отправлять одно сообщение в 5 секунд");
        rooms.Send(id, user, text.Trim(), now);
        rooms.Touch(id, user, now);
        updates.ForRoom(room);
        return new RoomMessage(member.Profile, text.Trim(), now);
    }

    public Invitation Invite(Guid user, Guid friend)
    {
        var room = rooms.Current(user) ?? throw new ApiException(409, "Сначала присоединитесь к комнате");
        if (room.Members.ContainsKey(friend)) throw new ApiException(409, "Пользователь уже в комнате");
        if (room.Excluded.Contains(friend)) throw new ApiException(409, "Этого пользователя нельзя пригласить в комнату");
        if (friends.Between(user, friend)?.Accepted != true) throw new ApiException(403, "Пригласить можно только друга");
        var now = Now;
        var invitation = room.Invitations.FirstOrDefault(i => i.Recipient == friend && i.ExpiresAt > now);
        if (invitation == null)
        {
            invitation = rooms.Invite(room.Id, user, friend, now);
            updates.ForUser(friend);
        }
        return invitation;
    }

    public List<RoomInvitation> Invitations(Guid user)
    {
        var now = Now;
        var result = new List<RoomInvitation>();
        foreach (var id in rooms.InvitedRooms(user, now))
        {
            var room = Required(user, id);
            var invite = room.Invitations.Single(i => i.Recipient == user);
            result.Add(new RoomInvitation(invite.Id, invite.ExpiresAt, friends.Profile(invite.Sender)!,
                id, room.Name, Summary(room), now));
        }
        return result;
    }

    private Invitation RequireInvitation(Room room, Guid user, long id)
    {
        var invitation = room.Invitations.Find(i => i.Id == id && i.Recipient == user);
        if (invitation == null) throw new ApiException(404, InvalidInvite);
        if (invitation.ExpiresAt <= Now) throw new ApiException(410, "Срок действия приглашения истёк");
        return invitation;
    }

    private Room InvitationRoom(Guid user, long id)
    {
        var roomId = rooms.InvitationRoom(user, id) ?? throw new ApiException(404, InvalidInvite);
        var room = rooms.Find(roomId) ?? throw new ApiException(410, Closed);
        if (room.Excluded.Contains(user)) throw new ApiException(403, Excluded);
        return room;
    }

    public RoomView OpenInvitation(Guid user, long id)
    {
        var room = InvitationRoom(user, id);
        RequireInvitation(room, user, id);
        return BuildView(user, room);
    }

    public void Decline(Guid user, long id)
    {
        var room = InvitationRoom(user, id);
        RequireInvitation(room, user, id);
        rooms.Decline(user, id);
        updates.ForUser(user);
    }

    public void Expire()
    {
        rooms.LockCommunity();
        var now = Now;
        foreach (var user in rooms.Inactive(now.AddHours(-24)))
        {
            var member = rooms.Current(user)!.Members[user];
            Depart(user, member.LastAction.AddHours(24));
            updates.Notify(user, "Ваше участие в комнате прекращено из-за длительного бездействия");
        }

        foreach (var id in rooms.Empty(now.AddMinutes(-10)))
        {
            updates.ForRoom(rooms.Find(id)!);
            rooms.Close(id, now);
        }
    }
}
