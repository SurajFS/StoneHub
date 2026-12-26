using Identity.Application;
using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Blocks;

// Idempotent: blocking someone already blocked succeeds.
public sealed class BlockUserCommandHandler(IUserBlockRepository blocks, IUserDirectory userDirectory)
    : IRequestHandler<BlockUserCommand, Result>
{
    public async Task<Result> Handle(BlockUserCommand request, CancellationToken ct)
    {
        if (await blocks.GetAsync(request.CallerId, request.UserId, ct) is not null)
            return Result.Success();

        var user = await userDirectory.GetAsync(request.UserId, ct);
        if (user is null)
            return Result.NotFound("User not found.");

        var block = UserBlock.Create(request.CallerId, request.UserId, user.Name);
        if (block.IsFailure)
            return block;

        blocks.Add(block.Value);
        await blocks.SaveChangesAsync(ct);
        return Result.Success();
    }
}
