using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Catalog.Infrastructure.Persistence;

public sealed class CatalogUserDataEraser(CatalogDbContext dbContext) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, CancellationToken ct = default)
    {
        // Includes soft-deleted listings; their ProductMedia rows go with them (FK cascade).
        await dbContext.Products.IgnoreQueryFilters().Where(p => p.SellerId == userId).ExecuteDeleteAsync(ct);
        await dbContext.SellerPromotionStatuses.Where(s => s.Id == userId).ExecuteDeleteAsync(ct);
    }
}
