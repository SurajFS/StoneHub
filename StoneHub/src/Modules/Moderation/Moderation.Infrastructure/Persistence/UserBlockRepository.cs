using Microsoft.EntityFrameworkCore;
using Moderation.Domain;

namespace Moderation.Infrastructure.Persistence;

public sealed class UserBlockRepository(ModerationDbContext dbContext) : IUserBlockRepository
{
    public Task<UserBlock?> GetAsync(Guid blockerId, Guid blockedId, CancellationToken ct = default) =>
        dbContext.UserBlocks.FirstOrDefaultAsync(b => b.BlockerId == blockerId && b.BlockedId == blockedId, ct);

    public async Task<IReadOnlyList<UserBlock>> GetByBlockerAsync(Guid blockerId, CancellationToken ct = default) =>
        await dbContext.UserBlocks
            .AsNoTracking()
            .Where(b => b.BlockerId == blockerId)
            .OrderByDescending(b => b.CreatedAt)
            .ToListAsync(ct);

    public void Add(UserBlock block) => dbContext.UserBlocks.Add(block);

    public void Remove(UserBlock block) => dbContext.UserBlocks.Remove(block);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
