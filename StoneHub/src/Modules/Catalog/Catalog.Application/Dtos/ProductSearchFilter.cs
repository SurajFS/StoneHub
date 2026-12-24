namespace Catalog.Application.Dtos;

public sealed record ProductSearchFilter(
    Guid? CategoryId = null,
    Guid? SubcategoryId = null,
    string? Keyword = null,
    string? SellerName = null,
    string? Location = null,
    string? OwnerType = null,
    decimal? MinPrice = null,
    decimal? MaxPrice = null,
    bool InStockOnly = false,
    decimal? MaxMinimumOrderQuantity = null,
    string? SortBy = null,
    int Page = 1,
    int PageSize = 20,
    // Exact owner match for a seller's storefront. Trailing + optional so positional callers are unaffected.
    Guid? SellerId = null,
    // Owners the caller has blocked or been blocked by. Filled in by the search handler, never by a client.
    IReadOnlyList<Guid>? ExcludedSellerIds = null);
