namespace Moderation.Domain;

public interface IUserBlockRepository
{
    Task<UserBlock?> GetAsync(Guid blockerId, Guid blockedId, CancellationToken ct = default);
    Task<IReadOnlyList<UserBlock>> GetByBlockerAsync(Guid blockerId, CancellationToken ct = default);
    void Add(UserBlock block);
    void Remove(UserBlock block);
    Task SaveChangesAsync(CancellationToken ct = default);
}
