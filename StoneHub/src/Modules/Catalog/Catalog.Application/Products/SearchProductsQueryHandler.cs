using Catalog.Application.Dtos;
using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Catalog.Application.Products;

public sealed class SearchProductsQueryHandler(IProductQueryService productQueryService, IBlockList blockList)
    : IRequestHandler<SearchProductsQuery, PagedResult<ProductDto>>
{
    public async Task<PagedResult<ProductDto>> Handle(SearchProductsQuery request, CancellationToken ct)
    {
        var hidden = await blockList.GetHiddenUserIdsAsync(request.CallerId, ct);
        return await productQueryService.SearchAsync(request.Filter with { ExcludedSellerIds = hidden }, ct);
    }
}
