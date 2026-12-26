using MediatR;
using Moderation.Application.Dtos;
using Moderation.Domain;

namespace Moderation.Application.Blocks;

public sealed record GetBlockedUsersQuery(Guid CallerId) : IRequest<IReadOnlyList<BlockedUserDto>>;

public sealed class GetBlockedUsersQueryHandler(IUserBlockRepository blocks)
    : IRequestHandler<GetBlockedUsersQuery, IReadOnlyList<BlockedUserDto>>
{
    public async Task<IReadOnlyList<BlockedUserDto>> Handle(GetBlockedUsersQuery request, CancellationToken ct) =>
        (await blocks.GetByBlockerAsync(request.CallerId, ct))
            .Select(b => new BlockedUserDto(b.BlockedId, b.BlockedName, b.CreatedAt))
            .ToList();
}
