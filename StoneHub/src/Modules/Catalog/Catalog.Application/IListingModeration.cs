namespace Catalog.Application;

// Published contract: lets the Moderation module take down a reported listing.
public interface IListingModeration
{
    // Does nothing if the listing is already gone.
    Task RemoveAsync(Guid productId, CancellationToken ct = default);
}
