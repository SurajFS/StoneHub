using Billing.Application;
using MediatR;
using Messaging.Application.Dtos;
using Moderation.Domain;

namespace Messaging.Application;

public sealed record GetConversationsQuery(Guid UserId) : IRequest<IReadOnlyList<ConversationDto>>;

// A Free seller/wholesaler still sees who wrote and when (and unread counts), so they know there's
// something waiting, but not what was said: the preview is withheld and each row is marked locked.
public sealed class GetConversationsQueryHandler(
    IMessagingQueryService queryService, IPlanEntitlements entitlements, IBlockList blockList)
    : IRequestHandler<GetConversationsQuery, IReadOnlyList<ConversationDto>>
{
    public async Task<IReadOnlyList<ConversationDto>> Handle(GetConversationsQuery request, CancellationToken ct)
    {
        // Threads with people the caller blocked disappear from their list, and come back on unblock.
        var blocked = await blockList.GetBlockedByAsync(request.UserId, ct);
        var conversations = (await queryService.GetConversationsAsync(request.UserId, ct))
            .Where(row => !blocked.Contains(row.CounterpartId))
            .ToList();
        if (await entitlements.CanUseOwnerFeaturesAsync(request.UserId, ct))
            return conversations;

        return conversations.Select(row => row with { LastMessagePreview = null, IsLocked = true }).ToList();
    }
}
