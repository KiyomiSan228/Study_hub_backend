using StudyHub_Project.Server.Models;

namespace StudyHub_Project.Server.Data.Repositories;

public class InMemoryCampfireRepository(InMemoryDataStore store) : ICampfireRepository
{
    public Campfire? Find(Guid userId) => store.Fires.GetValueOrDefault(userId);
    public void Save(Campfire fire) => store.Fires[fire.UserId] = fire;
}
