using MediatR;
using SharedKernel;

namespace Moderation.Application.Blocks;

public sealed record BlockUserCommand(Guid CallerId, Guid UserId) : IRequest<Result>;
