using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Blocks;

// Idempotent: unblocking someone who isn't blocked succeeds.
public sealed class UnblockUserCommandHandler(IUserBlockRepository blocks) : IRequestHandler<UnblockUserCommand, Result>
{
    public async Task<Result> Handle(UnblockUserCommand request, CancellationToken ct)
    {
        var block = await blocks.GetAsync(request.CallerId, request.UserId, ct);
        if (block is not null)
        {
            blocks.Remove(block);
            await blocks.SaveChangesAsync(ct);
        }

        return Result.Success();
    }
}
