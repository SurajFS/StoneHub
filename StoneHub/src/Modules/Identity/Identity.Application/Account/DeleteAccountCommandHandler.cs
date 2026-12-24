using MediatR;
using SharedKernel;

namespace Identity.Application.Account;

public sealed class DeleteAccountCommandHandler(
    IIdentityService identityService,
    IEnumerable<IUserDataEraser> erasers) : IRequestHandler<DeleteAccountCommand, Result>
{
    private const string AdminRole = "Admin";

    public async Task<Result> Handle(DeleteAccountCommand request, CancellationToken ct)
    {
        var user = await identityService.GetUserByIdAsync(request.UserId, ct);
        if (user.IsFailure)
            return user;
        if (user.Value.Role == AdminRole)
            return Result.Forbidden("Admin accounts can't be deleted from the app.");

        // A field error, not a 401: clients treat a 401 as an expired session.
        if (!await identityService.CheckPasswordAsync(request.UserId, request.Password, ct))
            return Result.ValidationFailure(new Dictionary<string, string[]>
            {
                [nameof(request.Password)] = ["Incorrect password."],
            });

        // From here on the deletion runs to the end even if the client disconnects.
        foreach (var eraser in erasers)
            await eraser.EraseAsync(request.UserId, CancellationToken.None);

        return await identityService.DeleteUserAsync(request.UserId, CancellationToken.None);
    }
}
