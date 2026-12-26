using MediatR;
using SharedKernel;

namespace Identity.Application.Account;

// Permanently deletes the caller's account and everything stored about them. The password is
// asked for again so an unlocked phone isn't enough.
public sealed record DeleteAccountCommand(Guid UserId, string Password) : IRequest<Result>;
