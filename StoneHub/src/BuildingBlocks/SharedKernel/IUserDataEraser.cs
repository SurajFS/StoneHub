namespace SharedKernel;

// Published contract for account deletion: every module that stores data about a user registers
// one. Identity runs them all, then removes the login last, so a failure part-way leaves an
// account that can simply retry. Implementations must therefore be safe to run twice, and must
// throw rather than swallow a failure.
public interface IUserDataEraser
{
    Task EraseAsync(Guid userId, CancellationToken ct = default);
}
