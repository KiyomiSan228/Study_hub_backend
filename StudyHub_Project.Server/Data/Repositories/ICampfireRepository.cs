using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public interface ICampfireRepository
{
    Campfire? Find(Guid userId);
    void Save(Campfire fire);
}
