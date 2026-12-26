using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Inquiries.Infrastructure.Persistence;

public sealed class InquiriesUserDataEraser(InquiryDbContext dbContext) : IUserDataEraser
{
    public Task EraseAsync(Guid userId, CancellationToken ct = default) =>
        dbContext.Inquiries.Where(i => i.SellerId == userId || i.WholesalerId == userId).ExecuteDeleteAsync(ct);
}
