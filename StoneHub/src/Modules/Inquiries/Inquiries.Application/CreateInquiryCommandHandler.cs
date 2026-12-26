using Billing.Application;
using Catalog.Application;
using Identity.Application;
using Inquiries.Domain;
using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Inquiries.Application;

public sealed class CreateInquiryCommandHandler(
    IInquiryRepository inquiryRepository,
    IProductLookup productLookup,
    ISellerDirectory sellerDirectory,
    IPlanEntitlements entitlements,
    IBlockList blockList) : IRequestHandler<CreateInquiryCommand, Result<Guid>>
{
    public async Task<Result<Guid>> Handle(CreateInquiryCommand request, CancellationToken ct)
    {
        if (!await entitlements.CanUseOwnerFeaturesAsync(request.SellerId, ct))
            return Result.PaymentRequired<Guid>(InquiryPlanMessages.InquiriesNeedPlan);

        var product = await productLookup.GetOwnerInfoAsync(request.ProductId, ct);
        if (product is null || !product.IsActive)
            return Result.NotFound<Guid>("Product not found.");
        if (!string.Equals(product.OwnerType, "Wholesaler", StringComparison.OrdinalIgnoreCase))
            return Result.Failure<Guid>("Inquiries can only be sent for wholesale listings.");
        if (product.OwnerId == request.SellerId)
            return Result.Failure<Guid>("You cannot inquire about your own listing.");
        if (await blockList.IsBlockedBetweenAsync(request.SellerId, product.OwnerId, ct))
            return Result.Forbidden<Guid>("You can't send inquiries to this account.");

        var seller = await sellerDirectory.GetByUserIdAsync(request.SellerId, ct);

        var result = Inquiry.Create(
            request.SellerId, product.OwnerId, request.ProductId, product.Title,
            seller?.Name, request.Quantity, request.Message);
        if (result.IsFailure)
            return Result.Failure<Guid>(result);

        inquiryRepository.Add(result.Value);
        await inquiryRepository.SaveChangesAsync(ct);

        return Result.Success(result.Value.Id);
    }
}
