using System.Threading.RateLimiting;
using Microsoft.Extensions.Options;

namespace StoneHub.Api.RateLimiting;

// Caps password guessing at login. Not an [EnableRateLimiting] policy because the key needs the email
// from the request body.
//
// The tight limit is per email *and* client IP, not per account: an account-wide lock would let anyone
// lock a user out by typing wrong passwords. The loose per-IP limit covers one client trying many
// emails; it's loose because many mobile users share an IP. Counts are in memory, so a restart clears
// them, and guessing spread over many IPs isn't covered.
public sealed class LoginAttemptLimiter : IDisposable
{
    private readonly PartitionedRateLimiter<LoginAttempt> _limiter;

    public LoginAttemptLimiter(IOptions<RateLimitingSettings> options)
    {
        var settings = options.Value;

        // Per-IP first: once it's exhausted, made-up emails stop creating new buckets.
        _limiter = PartitionedRateLimiter.CreateChained(
            PartitionedRateLimiter.Create<LoginAttempt, string>(attempt =>
                RateLimitPartition.GetFixedWindowLimiter(attempt.ClientIp, _ => settings.LoginPerClient.ToLimiterOptions())),
            PartitionedRateLimiter.Create<LoginAttempt, LoginAttempt>(attempt =>
                RateLimitPartition.GetFixedWindowLimiter(attempt, _ => settings.LoginPerEmail.ToLimiterOptions())));
    }

    // Counts this attempt, right or wrong. Counting before the password check means parallel requests
    // can't slip past the limit.
    public bool TryAcquire(string email, string? clientIp)
    {
        // Normalized the way ASP.NET Identity looks emails up, so case variants share one bucket.
        var attempt = new LoginAttempt(clientIp ?? "unknown", email.Normalize().ToUpperInvariant());
        using var lease = _limiter.AttemptAcquire(attempt);
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();

    private sealed record LoginAttempt(string ClientIp, string Email);
}
