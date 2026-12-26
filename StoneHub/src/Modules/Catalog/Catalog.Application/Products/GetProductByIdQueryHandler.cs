using Catalog.Application.Dtos;
using MediatR;
using Moderation.Domain;

namespace Catalog.Application.Products;

public sealed class GetProductByIdQueryHandler(IProductQueryService productQueryService, IBlockList blockList)
    : IRequestHandler<GetProductByIdQuery, ProductDto?>
{
    public async Task<ProductDto?> Handle(GetProductByIdQuery request, CancellationToken ct)
    {
        var product = await productQueryService.GetByIdAsync(request.Id, ct);
        if (product is null || await blockList.IsBlockedBetweenAsync(request.CallerId, product.SellerId, ct))
            return null;

        return product;
    }
}
