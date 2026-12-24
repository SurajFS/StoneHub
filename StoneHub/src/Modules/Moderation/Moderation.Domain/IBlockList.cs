namespace Moderation.Domain;

// Published contract: who can't see or contact whom. A block works in both directions, so
// callers ask about a pair and don't need to know which side made it.
public interface IBlockList
{
    Task<bool> IsBlockedBetweenAsync(Guid userOne, Guid userTwo, CancellationToken ct = default);

    // Everyone this user has blocked or been blocked by.
    Task<IReadOnlyList<Guid>> GetHiddenUserIdsAsync(Guid userId, CancellationToken ct = default);

    // Only the people this user chose to block.
    Task<IReadOnlyList<Guid>> GetBlockedByAsync(Guid userId, CancellationToken ct = default);
}
