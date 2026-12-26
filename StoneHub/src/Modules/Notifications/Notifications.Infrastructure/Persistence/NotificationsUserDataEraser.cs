using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Notifications.Infrastructure.Persistence;

public sealed class NotificationsUserDataEraser(NotificationsDbContext dbContext) : IUserDataEraser
{
    public Task EraseAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.DeviceTokens.Where(d => d.UserId == userId).ExecuteDeleteAsync(ct);
}
