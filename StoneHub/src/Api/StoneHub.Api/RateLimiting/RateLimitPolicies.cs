namespace StoneHub.Api.RateLimiting;

// Names of the rate-limit policies, referenced by [EnableRateLimiting] on the endpoints they guard.
public static class RateLimitPolicies
{
    // Anonymous, signature-checked payment-gateway webhooks. Each delivery costs an HMAC and a
    // DB read before it can be rejected, so floods are capped per client IP.
    public const string PaymentWebhook = "payment-webhook";

    // Account deletion checks the password, so without a cap a stolen session could guess it.
    // Counted per signed-in user, not per IP: many users can share one mobile-network address.
    public const string AccountDeletion = "account-deletion";
}
