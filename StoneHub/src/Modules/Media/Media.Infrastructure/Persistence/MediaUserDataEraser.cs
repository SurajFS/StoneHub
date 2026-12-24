using Media.Application;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Media.Infrastructure.Persistence;

// Deletes the uploaded files from storage first, then their rows: the rows hold the only record
// of the storage keys, so a storage failure must leave them in place for a retry.
public sealed class MediaUserDataEraser(MediaDbContext dbContext, IStorageService storage) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, CancellationToken ct = default)
    {
        var keys = await dbContext.MediaAssets.Where(m => m.OwnerId == userId).Select(m => m.Key).ToListAsync(ct);
        if (keys.Count == 0)
            return;

        foreach (var key in keys)
            await storage.DeleteAsync(key, ct);

        await dbContext.MediaAssets.Where(m => m.OwnerId == userId).ExecuteDeleteAsync(ct);
    }
}
