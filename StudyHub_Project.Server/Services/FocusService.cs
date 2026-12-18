using StudyHub_Project.Server.Data;
using StudyHub_Project.Server.Data.Repositories;
using StudyHub_Project.Server.DTOs.Focus;
using StudyHub_Project.Server.Exceptions;
using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Services;

public class FocusService(IFocusSessionRepository sessions, CommunityState community, TimeProvider clock,
    LiveUpdates updates)
{
    private const int MaxSeconds = 12 * 60 * 60;
    // Клиент отправляет время с точностью до миллисекунд.
    private DateTimeOffset Now => DateTimeOffset.FromUnixTimeMilliseconds(clock.GetUtcNow().ToUnixTimeMilliseconds());

    public IReadOnlyList<FocusSession> GetAll(Guid userId)
    {
        Active(userId);
        var history = sessions.List(userId);
        foreach (var session in history) Prepare(session);
        return history;
    }

    private FocusSession Prepare(FocusSession session)
    {
        session.ServerTime = Now;
        if (community.SessionRooms.TryGetValue(session.Id, out var roomId))
            session.RoomId = roomId;
        return session;
    }

    public FocusSession? Active(Guid userId)
    {
        var session = sessions.Active(userId);
        if (session == null) return null;
        Refresh(session);
        return session.Status == FocusSessionStatus.Active ? session : null;
    }

    public FocusSession Start(Guid userId, StartFocusRequest input)
    {
        if (input.RoomId.HasValue)
        {
            if (community.Current(userId)?.Id != input.RoomId)
                throw new ApiException(403, "Сначала присоединитесь к комнате");
            if (input.PlannedSeconds != null)
                throw new ApiException(400, "Для фокуса в комнате длительность не задаётся");
        }
        else if (input.PlannedSeconds is null or < 60 or > MaxSeconds || input.PlannedSeconds % 60 != 0)
            throw new ApiException(400, "Укажите время от 1 минуты до 12 часов");

        var current = Active(userId);
        if (current != null)
        {
            if (current.RoomId == input.RoomId)
                throw new ApiException(409, "Сначала остановите текущий таймер");
            if (input.ReplaceSessionId != current.Id)
                throw new ApiException(409, "Подтвердите переключение режима фокуса");
            End(current, Now, FocusSessionStatus.Interrupted);
            Touch(current);
        }
        else if (input.ReplaceSessionId != null)
            throw new ApiException(409, "Таймер уже изменился. Обновите страницу");

        var session = new FocusSession
        {
            UserId = userId, RoomId = input.RoomId, StartedAt = Now,
            PlannedSeconds = input.PlannedSeconds ?? MaxSeconds
        };
        sessions.Add(session);
        if (input.RoomId.HasValue) community.SessionRooms[session.Id] = input.RoomId.Value;
        Touch(session);
        return Prepare(session);
    }

    private FocusSession Refresh(FocusSession session)
    {
        Prepare(session);
        if (session.Deadline <= Now)
            return End(session, session.Deadline.Value, FocusSessionStatus.Completed);
        return session;
    }

    public FocusSession Get(Guid userId, long id) =>
        Refresh(sessions.Find(userId, id) ?? throw new ApiException(404, "Сессия не найдена или удалена"));

    public FocusSession SetPaused(Guid userId, long id, bool paused)
    {
        var session = Get(userId, id);
        if (session.Status != FocusSessionStatus.Active) return session;
        var now = Now;

        if (paused && session.RunningSince != null)
        {
            var pause = new FocusPause { SessionId = id, PausedAt = now };
            sessions.Pause(pause);
            session.Pauses.Add(pause);
            Touch(session);
        }
        else if (!paused && session.RunningSince == null)
        {
            ClosePause(session, now);
            Touch(session);
        }
        return Prepare(session);
    }

    public FocusSession Finish(Guid userId, long id, FinishFocusRequest input)
    {
        var session = Get(userId, id);
        if (input.Status is not (FocusSessionStatus.Completed or FocusSessionStatus.Interrupted))
            throw new ApiException(400, "Некорректный статус завершения сессии");

        // В комнате ручная остановка завершает фокус. В личном режиме она прерывает таймер.
        bool manual = session.RoomId.HasValue || input.Status == FocusSessionStatus.Interrupted;
        var status = session.RoomId.HasValue ? FocusSessionStatus.Completed : FocusSessionStatus.Interrupted;
        if (session.Status != FocusSessionStatus.Active)
        {
            if (manual && input.EndedAt.HasValue)
                CorrectExpired(session, input.EndedAt.Value, status);
            return session;
        }

        // При повторной отправке учитываем момент нажатия кнопки, а не время доставки.
        var end = Now;
        if (manual && input.EndedAt < end)
            end = input.EndedAt.Value.ToUniversalTime();
        if (!manual && (session.Deadline == null || session.Deadline > end))
            throw new ApiException(409, "Время ещё не вышло");

        var result = End(session, end, status);
        Touch(session);
        return result;
    }

    public void Interrupt(Guid userId, Guid? roomId = null, long? sessionId = null, DateTimeOffset? at = null)
    {
        var session = sessionId.HasValue ? sessions.Find(userId, sessionId.Value) : sessions.Active(userId);
        if (session == null) return;
        if (session.Status != FocusSessionStatus.Active)
        {
            if (sessionId.HasValue && at.HasValue) CorrectExpired(session, at.Value, FocusSessionStatus.Interrupted);
            return;
        }
        Prepare(session);
        if (roomId.HasValue && session.RoomId != roomId) return;
        End(session, at?.ToUniversalTime() ?? Now, FocusSessionStatus.Interrupted);
    }

    // Если связь вернулась уже после дедлайна, сокращаем только автоматически
    // закончившийся таймер. Новую сессию и ранее прерванные записи не меняем.
    private void CorrectExpired(FocusSession session, DateTimeOffset originalEnd, FocusSessionStatus status)
    {
        if (session.Status != FocusSessionStatus.Completed ||
            session.FocusedMs != session.PlannedSeconds * 1000L || originalEnd >= session.EndedAt)
            return;

        var lastRun = session.Pauses.LastOrDefault()?.ResumedAt ?? session.StartedAt;
        if (originalEnd < lastRun)
            throw new ApiException(409, "Таймер уже изменился. Обновите страницу");
        session.EndedAt = originalEnd.ToUniversalTime();
        session.Status = status;
        sessions.Finish(session);
    }

    private FocusSession End(FocusSession session, DateTimeOffset end, FocusSessionStatus status)
    {
        var lastAction = session.RunningSince ?? session.Pauses[^1].PausedAt;
        if (end < lastAction || end > Now)
            throw new ApiException(409, "Таймер уже изменился. Обновите страницу");

        if (session.Deadline <= end)
        {
            end = session.Deadline.Value;
            status = FocusSessionStatus.Completed;
        }
        if (session.RunningSince == null) ClosePause(session, end);
        session.EndedAt = end;
        session.Status = status;
        sessions.Finish(session);
        if (session.RoomId is Guid id && community.Rooms.TryGetValue(id, out var room))
            updates.ForMembers(room);
        return Prepare(session);
    }

    private void ClosePause(FocusSession session, DateTimeOffset end)
    {
        var pause = session.Pauses[^1];
        pause.ResumedAt = end;
        sessions.Resume(pause);
    }

    private void Touch(FocusSession session)
    {
        if (session.RoomId is Guid id && community.Rooms.TryGetValue(id, out var room)
            && room.Members.TryGetValue(session.UserId, out var member))
        {
            // Запоздалое сохранение не продлевает участие и не отменяет более новое действие в чате.
            var actionTime = session.EndedAt ?? Now;
            if (actionTime > member.LastAction) member.LastAction = actionTime;
            updates.ForMembers(room);
        }
    }
}
