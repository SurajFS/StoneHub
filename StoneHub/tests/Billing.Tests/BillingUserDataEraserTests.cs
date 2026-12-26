using Billing.Application;
using Billing.Domain;
using Billing.Tests.Fakes;
using Xunit;

namespace Billing.Tests;

public sealed class BillingUserDataEraserTests
{
    private const string GatewayId = "sub_1";
    private readonly Guid _userId = Guid.NewGuid();
    private readonly InMemoryBillingStore _store = new();
    private readonly FakePaymentGateway _gateway = new();

    [Fact]
    public async Task FreeAccount_RowIsRemoved()
    {
        _store.Add(Subscription.CreateFree(_userId));

        await Erase();

        Assert.Null(await _store.GetByUserIdAsync(_userId));
        Assert.Empty(_gateway.CancelledImmediately);
    }

    [Fact]
    public async Task PayingAccount_StopsCharges_AndKeepsThePaymentRecord()
    {
        var subscription = Subscription.CreateFree(_userId);
        subscription.ApplyGatewayCharge(GatewayId, SubscriptionPlan.Basic, DateTimeOffset.UtcNow.AddDays(30));
        _store.Add(subscription);

        await Erase();
        await Erase(); // a retry must not cancel twice

        Assert.Equal(GatewayId, Assert.Single(_gateway.CancelledImmediately));
        Assert.False((await _store.GetByUserIdAsync(_userId))!.WillRenew);
    }

    [Fact]
    public async Task OfflinePaidAccount_KeepsThePaymentRecord()
    {
        var subscription = Subscription.CreateFree(_userId);
        subscription.ActivatePlan(SubscriptionPlan.Premium, DateTimeOffset.UtcNow.AddDays(30), "Cash");
        _store.Add(subscription);

        await Erase();

        Assert.NotNull(await _store.GetByUserIdAsync(_userId));
    }

    [Fact]
    public Task NoSubscription_IsFine() => Erase();

    private Task Erase() => new BillingUserDataEraser(_store, _gateway).EraseAsync(_userId);
}
