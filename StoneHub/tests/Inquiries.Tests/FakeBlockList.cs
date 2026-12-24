using Moderation.Domain;

namespace Inquiries.Tests;

// Blocks are pairs: (blocker, blocked).
internal sealed class FakeBlockList(params (Guid Blocker, Guid Blocked)[] blocks) : IBlockList
{
    public Task<bool> IsBlockedBetweenAsync(Guid userOne, Guid userTwo, CancellationToken ct = default) =>
        Task.FromResult(blocks.Contains((userOne, userTwo)) || blocks.Contains((userTwo, userOne)));

    public Task<IReadOnlyList<Guid>> GetHiddenUserIdsAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(blocks
            .Where(b => b.Blocker == userId || b.Blocked == userId)
            .Select(b => b.Blocker == userId ? b.Blocked : b.Blocker)
            .ToList());

    public Task<IReadOnlyList<Guid>> GetBlockedByAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult<IReadOnlyList<Guid>>(blocks.Where(b => b.Blocker == userId).Select(b => b.Blocked).ToList());
}
