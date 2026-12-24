using Catalog.Application;
using Catalog.Application.Dtos;
using Catalog.Application.Products;
using SharedKernel;
using Xunit;

namespace Catalog.Tests;

public sealed class BlockedSellerTests
{
    private readonly Guid _caller = Guid.NewGuid();
    private readonly Guid _seller = Guid.NewGuid();

    [Fact]
    public async Task Search_ExcludesBlockedSellers_InBothDirections()
    {
        var blockedMe = Guid.NewGuid();
        var queries = new RecordingQueries(_seller);

        await new SearchProductsQueryHandler(queries, new FakeBlockList((_caller, _seller), (blockedMe, _caller)))
            .Handle(new SearchProductsQuery(new ProductSearchFilter(), _caller), CancellationToken.None);

        Assert.Equal([_seller, blockedMe], queries.LastFilter!.ExcludedSellerIds!);
    }

    [Fact]
    public async Task Detail_IsMissing_OnlyWhileBlocked()
    {
        Assert.Null(await Open(new FakeBlockList((_seller, _caller))));
        Assert.NotNull(await Open(new FakeBlockList()));
    }

    private Task<ProductDto?> Open(FakeBlockList blocks) =>
        new GetProductByIdQueryHandler(new RecordingQueries(_seller), blocks)
            .Handle(new GetProductByIdQuery(Guid.NewGuid(), _caller), CancellationToken.None);

    private sealed class RecordingQueries(Guid sellerId) : IProductQueryService
    {
        public ProductSearchFilter? LastFilter { get; private set; }

        public Task<ProductDto?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult<ProductDto?>(new ProductDto(
                id, sellerId, "Seller", "Makrana white", Guid.NewGuid(), null, null, null, null, null, "Slab", [],
                10m, 250m, "INR", null, null, null, null, true, true, false, [], [], [], DateTimeOffset.UtcNow));

        public Task<PagedResult<ProductDto>> SearchAsync(ProductSearchFilter filter, CancellationToken ct = default)
        {
            LastFilter = filter;
            return Task.FromResult(new PagedResult<ProductDto>([], 0, 1, 20));
        }

        public Task<IReadOnlyList<ProductDto>> GetBySellerAsync(Guid sellerId, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
