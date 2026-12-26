namespace Billing.Domain;

public interface ISubscriptionRepository
{
    Task<Subscription?> GetByUserIdAsync(Guid userId, CancellationToken ct = default);

    // Matches either the paying gateway subscription or an unpaid checkout's.
    Task<Subscription?> GetByGatewaySubscriptionIdAsync(string gatewaySubscriptionId, CancellationToken ct = default);

    // For the daily expiry sweep: paid + Active rows past their expiry date.
    Task<IReadOnlyList<Subscription>> GetDueForExpiryAsync(DateTimeOffset now, CancellationToken ct = default);

    void Add(Subscription subscription);
    void Remove(Subscription subscription);

    Task SaveChangesAsync(CancellationToken ct = default);
}
