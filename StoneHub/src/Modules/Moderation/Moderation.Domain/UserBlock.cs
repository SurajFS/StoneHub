using SharedKernel;

namespace Moderation.Domain;

// One user blocking another. The name is copied at block time so the "Blocked users" list can be
// shown without reaching into Identity.
public sealed class UserBlock : Entity<Guid>
{
    public Guid BlockerId { get; private set; }
    public Guid BlockedId { get; private set; }
    public string BlockedName { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }

    private UserBlock() { }

    private UserBlock(Guid id, Guid blockerId, Guid blockedId, string blockedName) : base(id)
    {
        BlockerId = blockerId;
        BlockedId = blockedId;
        BlockedName = blockedName;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Result<UserBlock> Create(Guid blockerId, Guid blockedId, string blockedName) =>
        blockerId == blockedId
            ? Result.Failure<UserBlock>("You can't block yourself.")
            : Result.Success(new UserBlock(Guid.NewGuid(), blockerId, blockedId, blockedName));
}
