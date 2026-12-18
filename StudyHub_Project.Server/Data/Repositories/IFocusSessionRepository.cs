using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public interface IFocusSessionRepository
{
    IReadOnlyList<FocusSession> List(Guid userId);
    IReadOnlyList<FocusSession> ActiveInRoom(long roomId);
    FocusSession? Active(Guid userId);
    FocusSession? Find(Guid userId, long id);
    IReadOnlyList<Guid> DueUsers();
    void Add(FocusSession session);
    void Pause(FocusPause pause);
    void Resume(FocusPause pause);
    void Finish(FocusSession session);
}
