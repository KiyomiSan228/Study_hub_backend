using System.Security.Cryptography;
using System.Text.RegularExpressions;
using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.DTOs;
using StudyHub_Project.Server.Exceptions;

namespace StudyHub_Project.Server.Services;

public class RoomService(CommunityState state, FocusService focus, TimeProvider clock,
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
        var rooms = state.Rooms.Values.Where(r => !r.IsPrivate && !r.Excluded.Contains(user));
        if (!string.IsNullOrWhiteSpace(query))
            rooms = rooms.Where(r => r.Name.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase)
                || r.Address.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrEmpty(category)) rooms = rooms.Where(r => r.Category == category);
        if (available) rooms = rooms.Where(r => r.Members.Count < r.Capacity);
        rooms = sort switch
        {
            "newest" => rooms.OrderByDescending(r => r.CreatedAt),
            "oldest" => rooms.OrderBy(r => r.CreatedAt),
            "fullest" => rooms.OrderByDescending(r => (double)r.Members.Count / r.Capacity),
            "emptiest" => rooms.OrderBy(r => (double)r.Members.Count / r.Capacity),
            _ => throw new ApiException(400, "Неверная сортировка")
        };
        var items = rooms.Skip((page - 1) * 20).Take(20).Select(Summary).ToList();
        return new RoomCatalog(page, rooms.Count(), items);
    }

    private static RoomCard Summary(Room room) =>
        new(room.Id, room.Name, room.Description, room.Category, room.IsPrivate,
            room.Capacity, room.Members.Count, room.CreatedAt, room.OwnerId);

    private Room Required(Guid user, Guid id)
    {
        if (!state.Rooms.TryGetValue(id, out var room)) throw new ApiException(404, Closed);
        if (room.Excluded.Contains(user)) throw new ApiException(403, Excluded);
        return room;
    }

    private Room Owned(Guid user, Guid id)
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
            if (state.Rooms.Values.Any(r => r.Id != room.Id &&
                r.Address.Equals(address, StringComparison.OrdinalIgnoreCase)))
                throw new ApiException(409, "Этот адрес комнаты уже используется");
        }
        room.Capacity = input.Capacity;
        room.IsPrivate = input.IsPrivate.Value;
        room.Address = address;
    }

    public RoomView Create(Guid user, RoomInput input)
    {
        if (state.Current(user)?.OwnerId == user) throw new ApiException(409, "У вас уже есть активная комната");
        if (state.LastCreated.GetValueOrDefault(user).AddMinutes(1) > Now)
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
        var view = Enter(user, room, input.PreviousMembershipId);
        state.Rooms.Add(room.Id, room);
        state.LastCreated[user] = Now;
        return view;
    }

    public RoomView Update(Guid user, Guid id, RoomSettings input)
    {
        var room = Owned(user, id);
        // При смене типа доступа карточка может появиться в каталоге или исчезнуть из него.
        var participants = Participants(room);
        bool wasPublic = !room.IsPrivate;
        Configure(room, input);
        updates.ForRoom(room, wasPublic);
        return BuildView(user, room, participants);
    }

    public CurrentRoom Current(Guid user)
    {
        var room = state.Current(user);
        state.Notices.Remove(user, out var notice);
        return new CurrentRoom(notice, room == null ? null : View(user, room.Id));
    }

    private Room FindByLink(string url)
    {
        if (!url.StartsWith(LinkBase, StringComparison.OrdinalIgnoreCase)
            || !Regex.IsMatch(url[LinkBase.Length..], @"^[a-zA-Z0-9-]+\z"))
            throw new ApiException(400, "Вставьте ссылку на комнату StudyHub");

        var address = url[LinkBase.Length..];
        return state.Rooms.Values.FirstOrDefault(r => r.Address.Equals(address, StringComparison.OrdinalIgnoreCase))
            ?? throw new ApiException(404, BadLink);
    }

    public RoomView OpenLink(Guid user, string url)
    {
        var room = Required(user, FindByLink(url).Id);
        if (room.IsPrivate && !room.Members.ContainsKey(user))
            room.LinkReaders.Add(user);
        return BuildView(user, room);
    }

    // Просмотр даёт только данные для текущего запроса. Для вступления проверяем основание заново.
    private void CheckAccess(Room room, Guid user, RoomAccess? access)
    {
        if (access?.InvitationId is Guid invitationId)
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

    public RoomView View(Guid user, Guid id)
    {
        var room = Required(user, id);
        CheckAccess(room, user, null);
        return BuildView(user, room);
    }

    private List<RoomParticipant> Participants(Room room) =>
        room.Members.Keys.Select(person => Participant(person, room.Id)).ToList();

    private RoomView BuildView(Guid user, Room room, List<RoomParticipant>? participants = null)
    {
        bool joined = room.Members.TryGetValue(user, out var membership);
        participants ??= joined ? Participants(room) : new List<RoomParticipant>();
        var messages = room.Messages.Select(m => new RoomMessage(state.Profiles[m.Author], m.Text, m.SentAt)).ToList();
        return new RoomView(Summary(room), membership?.Id, joined ? LinkBase + room.Address : null,
            participants, messages);
    }

    private RoomParticipant Participant(Guid person, Guid roomId)
    {
        var session = focus.Active(person);
        if (session?.RoomId != roomId)
            return new RoomParticipant(state.Profiles[person], "idle", null, null, Now);

        string status = session.RunningSince == null ? "paused" : "running";
        return new RoomParticipant(state.Profiles[person], status, session.FocusedMs, session.RunningSince, Now);
    }

    public RoomView Join(Guid user, Guid id, Guid? previousMembershipId, RoomAccess? access)
    {
        var room = Required(user, id);
        if (room.Members.ContainsKey(user)) return BuildView(user, room);
        CheckAccess(room, user, access);
        return Enter(user, room, previousMembershipId);
    }

    private RoomView Enter(Guid user, Room room, Guid? previousMembershipId)
    {
        if (!state.Profiles.ContainsKey(user)) throw new ApiException(409, "Сначала укажите юзернейм в настройках");
        if (room.Members.Count >= room.Capacity) throw new ApiException(409, "В комнате нет свободных мест");
        var previous = state.Current(user);
        if (previous?.Members[user].Id != previousMembershipId)
            throw new ApiException(409, "Подтвердите переход из текущей комнаты");
        // Если не удалось прочитать статусы участников, сохраняем прежнее место и фокус.
        var participants = Participants(room);
        participants.Add(new RoomParticipant(state.Profiles[user], "idle", null, null, Now));
        Depart(user);
        room.Members.Add(user, new Member(Now));
        room.OwnerId ??= user;
        room.EmptySince = null;
        foreach (var invitation in room.Invitations.Where(i => i.Recipient == user && i.ExpiresAt > Now))
            room.CancelledInvitations[invitation.Id] = user;
        room.Invitations.RemoveAll(i => i.Recipient == user);
        updates.ForRoom(room);
        return BuildView(user, room, participants);
    }

    public void Leave(Guid user, Guid id)
    {
        if (!Required(user, id).Members.ContainsKey(user)) throw new ApiException(409, "Вы не участник комнаты");
        Depart(user);
    }

    public void Depart(Guid user, DateTimeOffset? at = null)
    {
        var room = state.Current(user);
        if (room == null) return;
        focus.Interrupt(user, room.Id, at: at);
        updates.ForRoom(room);
        room.Members.Remove(user);
        if (room.Members.Count == 0)
        {
            room.EmptySince = at ?? Now;
            room.OwnerId = null;
        }
        else if (room.OwnerId == user)
            room.OwnerId = room.Members.OrderBy(m => m.Value.JoinedAt).First().Key;
    }

    public void Moderate(Guid user, Guid id, Guid target, bool exclude)
    {
        var room = Owned(user, id);
        if (user == target || !room.Members.ContainsKey(target))
            throw new ApiException(409, "Выберите другого участника комнаты");
        if (!exclude)
        {
            room.OwnerId = target;
            updates.ForMembers(room);
            return;
        }
        Depart(target);
        room.Excluded.Add(target);
        room.Invitations.RemoveAll(i => i.Recipient == target || i.Sender == target);
        state.Notices[target] = Excluded;
    }

    public RoomMessage Send(Guid user, Guid id, string text)
    {
        var room = Required(user, id);
        if (!room.Members.TryGetValue(user, out var member))
            throw new ApiException(403, "Отправлять сообщения могут только участники");
        if (string.IsNullOrWhiteSpace(text) || text.Length > 1000)
            throw new ApiException(400, "Введите сообщение длиной до 1000 символов");
        var now = Now;
        if (state.LastMessage.GetValueOrDefault(user).AddSeconds(5) > now)
            throw new ApiException(429, "Можно отправлять одно сообщение в 5 секунд");
        state.LastMessage[user] = member.LastAction = now;
        room.Messages.Add(new ChatMessage(user, text.Trim(), now));
        updates.ForRoom(room);
        return new RoomMessage(state.Profiles[user], text.Trim(), now);
    }

    public Invitation Invite(Guid user, Guid friend)
    {
        var room = state.Current(user) ?? throw new ApiException(409, "Сначала присоединитесь к комнате");
        if (room.Members.ContainsKey(friend)) throw new ApiException(409, "Пользователь уже в комнате");
        if (room.Excluded.Contains(friend)) throw new ApiException(409, "Этого пользователя нельзя пригласить в комнату");
        if (state.Between(user, friend)?.Accepted != true) throw new ApiException(403, "Пригласить можно только друга");
        var invitation = room.Invitations.FirstOrDefault(i => i.Recipient == friend && i.ExpiresAt > Now);
        if (invitation == null)
        {
            invitation = new Invitation(Guid.NewGuid(), user, friend, Now.AddMinutes(10));
            room.Invitations.Add(invitation);
            updates.ForUser(friend);
        }
        return invitation;
    }

    public List<RoomInvitation> Invitations(Guid user)
    {
        var now = Now;
        return state.Rooms.Values.SelectMany(room => room.Invitations
            .Where(i => i.Recipient == user && i.ExpiresAt > now)
            .Select(i => new RoomInvitation(i.Id, i.ExpiresAt, state.Profiles[i.Sender],
                room.Id, room.Name, Summary(room), now))).ToList();
    }

    private Invitation RequireInvitation(Room room, Guid user, Guid id)
    {
        var invitation = room.Invitations.Find(i => i.Id == id && i.Recipient == user);
        if (invitation == null) throw new ApiException(404, InvalidInvite);
        if (invitation.ExpiresAt <= Now) throw new ApiException(410, "Срок действия приглашения истёк");
        return invitation;
    }

    private Room InvitationRoom(Guid user, Guid id)
    {
        foreach (var room in state.Rooms.Values)
        {
            if (room.Excluded.Contains(user) && room.CancelledInvitations.GetValueOrDefault(id) == user)
                throw new ApiException(403, Excluded);
            if (room.Invitations.Any(i => i.Id == id && i.Recipient == user)) return room;
        }
        if (state.ClosedInvitations.TryGetValue(id, out var closed) && closed.Recipient == user)
            throw new ApiException(410, Closed);
        throw new ApiException(404, InvalidInvite);
    }

    public RoomView OpenInvitation(Guid user, Guid id)
    {
        var room = InvitationRoom(user, id);
        RequireInvitation(room, user, id);
        return BuildView(user, room);
    }

    public void Decline(Guid user, Guid id)
    {
        var room = InvitationRoom(user, id);
        room.Invitations.Remove(RequireInvitation(room, user, id));
        updates.ForUser(user);
    }

    public void Expire()
    {
        var now = Now;
        foreach (var invitation in state.ClosedInvitations.Values.Where(i => i.ExpiresAt.AddDays(1) <= now).ToList())
            state.ClosedInvitations.Remove(invitation.Id);
        foreach (var room in state.Rooms.Values.ToList())
        {
            var inactive = room.Members.Where(m => m.Value.LastAction.AddHours(24) < now)
                .OrderBy(m => m.Value.LastAction).ToList();
            foreach (var (id, member) in inactive)
            {
                Depart(id, member.LastAction.AddHours(24));
                state.Notices[id] = "Ваше участие в комнате прекращено из-за длительного бездействия";
            }
            room.Invitations.RemoveAll(i => i.ExpiresAt.AddDays(1) < now);
            if (room.EmptySince?.AddMinutes(10) <= now)
            {
                foreach (var invitation in room.Invitations)
                    state.ClosedInvitations[invitation.Id] = invitation;
                updates.ForRoom(room);
                state.Rooms.Remove(room.Id);
            }
        }
    }
}
