using Microsoft.Extensions.Options;
using StoneHub.Api.RateLimiting;
using Xunit;

namespace StoneHub.Api.Tests;

public sealed class LoginAttemptLimiterTests : IDisposable
{
    private const int PerEmail = 3;
    private const int PerClient = 5;

    private readonly LoginAttemptLimiter _limiter = new(Options.Create(new RateLimitingSettings
    {
        LoginPerEmail = new() { PermitLimit = PerEmail, WindowSeconds = 900 },
        LoginPerClient = new() { PermitLimit = PerClient, WindowSeconds = 900 },
    }));

    [Fact]
    public void RefusesAnEmail_OnceItsAttemptsAreUsed()
    {
        UseUp("a@test.local", "1.1.1.1");

        Assert.False(_limiter.TryAcquire("a@test.local", "1.1.1.1"));
    }

    [Fact]
    public void EmailCaseVariants_ShareOneLimit()
    {
        UseUp("a@test.local", "1.1.1.1");

        Assert.False(_limiter.TryAcquire("A@Test.Local", "1.1.1.1"));
    }

    [Fact]
    public void GuessingFromOneAddress_DoesNotLockTheUserOutElsewhere()
    {
        UseUp("a@test.local", "1.1.1.1");

        Assert.True(_limiter.TryAcquire("a@test.local", "2.2.2.2"));
    }

    [Fact]
    public void AnotherEmailOnTheSameAddress_IsNotAffected()
    {
        UseUp("a@test.local", "1.1.1.1");

        Assert.True(_limiter.TryAcquire("b@test.local", "1.1.1.1"));
    }

    [Fact]
    public void OneAddressTryingManyEmails_IsRefused()
    {
        for (var i = 0; i < PerClient; i++)
            Assert.True(_limiter.TryAcquire($"user{i}@test.local", "1.1.1.1"));

        Assert.False(_limiter.TryAcquire("another@test.local", "1.1.1.1"));
    }

    public void Dispose() => _limiter.Dispose();

    private void UseUp(string email, string clientIp)
    {
        for (var i = 0; i < PerEmail; i++)
            Assert.True(_limiter.TryAcquire(email, clientIp));
    }
}
