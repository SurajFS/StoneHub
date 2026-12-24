using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Advertising.Infrastructure.Persistence;

public sealed class AdvertisingUserDataEraser(AdvertisingDbContext dbContext) : IUserDataEraser
{
    public Task EraseAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.Campaigns.Where(c => c.SellerId == userId).ExecuteDeleteAsync(ct);
}
