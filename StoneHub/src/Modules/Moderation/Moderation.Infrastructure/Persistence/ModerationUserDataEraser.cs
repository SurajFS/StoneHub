using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Moderation.Infrastructure.Persistence;

// Blocks go, in both directions. Reports are kept as a safety record, so deleting an account
// can't be used to clear them, but one the user made no longer says who made it.
public sealed class ModerationUserDataEraser(ModerationDbContext dbContext) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, CancellationToken ct = default)
    {
        await dbContext.UserBlocks.Where(b => b.BlockerId == userId || b.BlockedId == userId).ExecuteDeleteAsync(ct);
        await dbContext.Reports
            .Where(r => r.ReporterId == userId)
            .ExecuteUpdateAsync(set => set.SetProperty(r => r.ReporterId, (Guid?)null), ct);
    }
}
