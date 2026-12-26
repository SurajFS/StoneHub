using Catalog.Application;
using Catalog.Domain;

namespace Catalog.Infrastructure.Persistence;

public sealed class ListingModeration(IProductRepository products) : IListingModeration
{
    public async Task RemoveAsync(Guid productId, CancellationToken ct = default)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null)
            return;

        product.Delete();
        await products.SaveChangesAsync(ct);
    }
}
