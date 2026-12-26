using Identity.Application;
using Identity.Application.Account;
using SharedKernel;
using Xunit;

namespace Identity.Tests;

public sealed class DeleteAccountTests
{
    private static readonly Guid UserId = Guid.NewGuid();
    private readonly List<string> _steps = [];

    [Fact]
    public async Task ErasesEveryModule_ThenTheLoginLast()
    {
        var result = await Delete(new FakeIdentity(_steps), "correct", new Eraser("a", _steps), new Eraser("b", _steps));

        Assert.True(result.IsSuccess);
        Assert.Equal(["a", "b", "login"], _steps);
    }

    [Fact]
    public async Task WrongPassword_IsAFieldError_AndErasesNothing()
    {
        var result = await Delete(new FakeIdentity(_steps), "wrong", new Eraser("a", _steps));

        Assert.Equal(ErrorType.Validation, result.ErrorType);
        Assert.Contains("Password", result.ValidationErrors.Keys);
        Assert.Empty(_steps);
    }

    [Fact]
    public async Task Admin_CannotSelfDelete()
    {
        var result = await Delete(new FakeIdentity(_steps, "Admin"), "correct", new Eraser("a", _steps));

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Empty(_steps);
    }

    [Fact]
    public async Task FailedEraser_KeepsTheLogin_SoTheUserCanRetry()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Delete(new FakeIdentity(_steps), "correct", new Eraser("a", _steps), new Eraser("boom", _steps, fails: true)));

        Assert.DoesNotContain("login", _steps);
    }

    private static Task<Result> Delete(IIdentityService identity, string password, params IUserDataEraser[] erasers) =>
        new DeleteAccountCommandHandler(identity, erasers)
            .Handle(new DeleteAccountCommand(UserId, password), CancellationToken.None);

    private sealed class Eraser(string name, List<string> steps, bool fails = false) : IUserDataEraser
    {
        public Task EraseAsync(Guid userId, CancellationToken ct = default)
        {
            if (fails)
                throw new InvalidOperationException("Storage unavailable.");
            steps.Add(name);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeIdentity(List<string> steps, string role = "Seller") : IIdentityService
    {
        public Task<Result<UserCredentials>> GetUserByIdAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(Result.Success(new UserCredentials(userId, "a@b.in", role)));

        public Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken ct = default) =>
            Task.FromResult(password == "correct");

        public Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default)
        {
            steps.Add("login");
            return Task.FromResult(Result.Success());
        }

        public Task<Result<Guid>> CreateUserAsync(string email, string password, string role, CancellationToken ct = default) =>
            throw new NotSupportedException();

        public Task<Result<UserCredentials>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
