using Billing.Application.Payments;
using Billing.Domain;
using SharedKernel;

namespace Billing.Application;

// Stops any further charges, then removes the subscription, unless the account ever had a paid
// plan: that row is a payment record we have to keep. It holds a user id, plan and dates only.
public sealed class BillingUserDataEraser(ISubscriptionRepository subscriptions, IPaymentGateway gateway) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, CancellationToken ct = default)
    {
        var subscription = await subscriptions.GetByUserIdAsync(userId, ct);
        if (subscription is null)
            return;

        if (subscription.WillRenew && subscription.GatewaySubscriptionId is { } gatewayId)
        {
            await gateway.CancelImmediatelyAsync(gatewayId, ct);
            subscription.StopRenewal();
        }

        if (!subscription.HasPaymentHistory)
            subscriptions.Remove(subscription);

        await subscriptions.SaveChangesAsync(ct);
    }
}
