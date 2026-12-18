using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class InMemoryUserRepository(InMemoryDataStore store) : IUserRepository
{
    public UserAccount? Find(Guid id) => store.Users.GetValueOrDefault(id);

    public UserAccount? ByLogin(string login) =>
        store.Users.Values.FirstOrDefault(u => u.Email == login || u.Phone == login);

    public void Add(UserAccount user) => store.Users.Add(user.Id, user);
    public void Update(UserAccount user) => store.Users[user.Id] = user;

    public void Delete(Guid id)
    {
        store.Users.Remove(id);
        store.Fires.Remove(id);
        foreach (var task in store.Tasks.Values.Where(t => t.UserId == id).ToList())
            store.Tasks.Remove(task.Id);
        foreach (var note in store.Notes.Values.Where(n => n.UserId == id).ToList())
            store.Notes.Remove(note.Id);
        foreach (var session in store.Sessions.Values.Where(s => s.UserId == id).ToList())
            store.Sessions.Remove(session.Id);
        foreach (var token in store.Tokens.Where(t => t.Value.UserId == id))
            store.Tokens.TryRemove(token.Key, out _);
        store.Attempts.RemoveAll(a => a.UserId == id);
    }

    public void OpenSession(Guid id, string hash, DateTimeOffset expires) =>
        store.Tokens[hash] = (id, expires);

    public Guid? Authenticate(string hash, DateTimeOffset now) =>
        store.Tokens.TryGetValue(hash, out var token) && token.Expires > now ? token.UserId : null;

    public void Revoke(string hash, DateTimeOffset now) => store.Tokens.TryRemove(hash, out _);

    public IReadOnlyList<LoginAttempt> LastAttempts(Guid? id, string login) =>
        store.Attempts.Where(a => id != null ? a.UserId == id : a.UserId == null && a.Login == login)
            .TakeLast(5).Reverse().ToList();

    public void ClearFailures(Guid? id, string login) => store.Attempts.RemoveAll(a =>
        !a.Success && (id != null ? a.UserId == id : a.UserId == null && a.Login == login));

    public void LogAttempt(LoginAttempt attempt) => store.Attempts.Add(attempt);
}
