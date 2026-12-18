using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public interface IUserRepository
{
    UserAccount? Find(Guid id);
    UserAccount? ByLogin(string login);
    bool UsernameTaken(Guid? id, string username);
    void Add(UserAccount user);
    void Update(UserAccount user);
    void Delete(Guid id);
    void OpenSession(Guid id, string hash, DateTimeOffset expires);
    Guid? Authenticate(string hash, DateTimeOffset now);
    void Revoke(string hash, DateTimeOffset now);
    IReadOnlyList<LoginAttempt> LastAttempts(Guid? id, string login);
    void ClearFailures(Guid? id, string login);
    void LogAttempt(LoginAttempt attempt);
}
