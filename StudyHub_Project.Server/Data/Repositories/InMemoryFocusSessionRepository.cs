using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class InMemoryFocusSessionRepository(InMemoryDataStore store, TimeProvider clock) : IFocusSessionRepository
{
    public IReadOnlyList<FocusSession> List(Guid userId) =>
        store.Sessions.Values.Where(s => s.UserId == userId).OrderByDescending(s => s.Id).ToList();

    public FocusSession? Active(Guid userId) =>
        store.Sessions.Values.SingleOrDefault(s => s.UserId == userId && s.Status == FocusSessionStatus.Active);

    public FocusSession? Find(Guid userId, long id) =>
        store.Sessions.TryGetValue(id, out var session) && session.UserId == userId ? session : null;

    public IReadOnlyList<Guid> DueUsers() => store.Sessions.Values
        .Where(s => s.Status == FocusSessionStatus.Active && s.Deadline <= clock.GetUtcNow())
        .Select(s => s.UserId).ToList();

    public void Add(FocusSession session)
    {
        session.Id = store.NextId++;
        store.Sessions.Add(session.Id, session);
    }

    // В памяти хранится тот же объект с коллекцией пауз, который меняет сервис.
    public void Pause(FocusPause pause) { }
    public void Resume(FocusPause pause) { }
    public void Finish(FocusSession session) { }
}
