using Microsoft.EntityFrameworkCore;
using Moderation.Domain;

namespace Moderation.Infrastructure.Persistence;

public sealed class BlockList(ModerationDbContext dbContext) : IBlockList
{
    public Task<bool> IsBlockedBetweenAsync(Guid userOne, Guid userTwo, CancellationToken ct = default) =>
        dbContext.UserBlocks.AnyAsync(
            b => (b.BlockerId == userOne && b.BlockedId == userTwo) || (b.BlockerId == userTwo && b.BlockedId == userOne), ct);

    public async Task<IReadOnlyList<Guid>> GetHiddenUserIdsAsync(Guid userId, CancellationToken ct = default) =>
        await dbContext.UserBlocks
            .Where(b => b.BlockerId == userId || b.BlockedId == userId)
            .Select(b => b.BlockerId == userId ? b.BlockedId : b.BlockerId)
            .Distinct()
            .ToListAsync(ct);

    public async Task<IReadOnlyList<Guid>> GetBlockedByAsync(Guid userId, CancellationToken ct = default) =>
        await dbContext.UserBlocks.Where(b => b.BlockerId == userId).Select(b => b.BlockedId).ToListAsync(ct);
}
