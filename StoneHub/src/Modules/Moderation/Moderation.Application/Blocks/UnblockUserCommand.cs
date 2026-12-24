using MediatR;
using SharedKernel;

namespace Moderation.Application.Blocks;

public sealed record UnblockUserCommand(Guid CallerId, Guid UserId) : IRequest<Result>;
