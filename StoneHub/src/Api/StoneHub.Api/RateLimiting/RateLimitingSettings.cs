using System.Threading.RateLimiting;

namespace StoneHub.Api.RateLimiting;

// Bound from the "RateLimiting" config section; the defaults apply when it's absent.
public sealed class RateLimitingSettings
{
    public const string SectionName = "RateLimiting";

    public FixedWindowSettings PaymentWebhook { get; set; } = new();

    // Every attempt counts, right or wrong. Enough for a few typos, too few to guess a password.
    public FixedWindowSettings AccountDeletion { get; set; } = new() { PermitLimit = 5, WindowSeconds = 900 };

    // See LoginAttemptLimiter.
    public FixedWindowSettings LoginPerEmail { get; set; } = new() { PermitLimit = 10, WindowSeconds = 900 };
    public FixedWindowSettings LoginPerClient { get; set; } = new() { PermitLimit = 100, WindowSeconds = 900 };
}

public sealed class FixedWindowSettings
{
    // Razorpay sends a handful of events per subscription per period, plus retries; 60 a minute
    // from one IP is far above legitimate traffic. A rejected delivery is retried by the gateway.
    public int PermitLimit { get; set; } = 60;
    public int WindowSeconds { get; set; } = 60;

    public FixedWindowRateLimiterOptions ToLimiterOptions() => new()
    {
        PermitLimit = PermitLimit,
        Window = TimeSpan.FromSeconds(WindowSeconds),
        QueueLimit = 0
    };
}
