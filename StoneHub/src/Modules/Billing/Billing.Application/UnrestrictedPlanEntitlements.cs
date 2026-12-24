namespace Billing.Application;

// SUBSCRIPTIONS PAUSED (2026-12-24, payment KYC pending): stands in for PlanEntitlements so sellers and
// wholesalers can list, chat and answer inquiries without a plan. Delete when plans return.
public sealed class UnrestrictedPlanEntitlements : IPlanEntitlements
{
    public Task<bool> CanUseOwnerFeaturesAsync(Guid userId, CancellationToken ct = default) =>
        Task.FromResult(true);
}
