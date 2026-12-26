using Catalog.Application;
using Identity.Application;
using Moderation.Application.Blocks;
using Moderation.Application.Reports;
using Moderation.Domain;
using SharedKernel;
using Xunit;

namespace Moderation.Tests;

public sealed class ModerationTests
{
    private readonly Store _store = new();
    private readonly Guid _caller = Guid.NewGuid();

    [Fact]
    public async Task Block_IsIdempotent_AndCopiesTheName()
    {
        var other = _store.AddUser("Ramesh Marbles");

        Assert.True((await Block(other)).IsSuccess);
        Assert.True((await Block(other)).IsSuccess);

        Assert.Equal("Ramesh Marbles", Assert.Single(_store.Blocks).BlockedName);
    }

    [Fact]
    public async Task Block_RejectsSelfAndUnknownUsers()
    {
        _store.AddUser("Me", _caller);

        Assert.Equal(ErrorType.Failure, (await Block(_caller)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Block(Guid.NewGuid())).ErrorType);
        Assert.Empty(_store.Blocks);
    }

    [Fact]
    public async Task Unblock_RemovesOnlyTheCallersOwnBlock()
    {
        var other = _store.AddUser("Other");
        _store.AddUser("Me", _caller);
        await Block(other);
        await new BlockUserCommandHandler(_store, _store).Handle(new BlockUserCommand(other, _caller), CancellationToken.None);

        var result = await new UnblockUserCommandHandler(_store).Handle(new UnblockUserCommand(_caller, other), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(other, Assert.Single(_store.Blocks).BlockerId);
    }

    [Fact]
    public async Task ReportListing_RecordsTheOwnerAndTitle_AndQueuesOnce()
    {
        var owner = Guid.NewGuid();
        var listing = _store.AddListing(owner, "Makrana white");

        Assert.True((await Report(ReportTargetType.Listing, listing)).IsSuccess);
        Assert.True((await Report(ReportTargetType.Listing, listing)).IsSuccess);

        var report = Assert.Single(_store.Reports);
        Assert.Equal((owner, "Makrana white", ReportStatus.Open), (report.ReportedUserId, report.TargetLabel, report.Status));
    }

    [Fact]
    public async Task Report_RejectsOwnListingAndMissingTargets()
    {
        var own = _store.AddListing(_caller, "Mine");

        Assert.Equal(ErrorType.Failure, (await Report(ReportTargetType.Listing, own)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Report(ReportTargetType.Listing, Guid.NewGuid())).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await Report(ReportTargetType.User, Guid.NewGuid())).ErrorType);
        Assert.Empty(_store.Reports);
    }

    [Fact]
    public async Task Resolve_CanRemoveTheListing_AndOnlyRunsOnce()
    {
        var listing = _store.AddListing(Guid.NewGuid(), "Fake");
        await Report(ReportTargetType.Listing, listing);
        var command = new ResolveReportCommand(_store.Reports[0].Id, "Stolen photos", RemoveListing: true);
        var handler = new ResolveReportCommandHandler(_store, _store);

        Assert.True((await handler.Handle(command, CancellationToken.None)).IsSuccess);
        Assert.Equal(ErrorType.Conflict, (await handler.Handle(command, CancellationToken.None)).ErrorType);

        Assert.Equal(ReportStatus.Resolved, _store.Reports[0].Status);
        Assert.Equal(listing, Assert.Single(_store.RemovedListings));
    }

    [Fact]
    public async Task Resolve_CannotRemoveAListingFromAUserReport()
    {
        await Report(ReportTargetType.User, _store.AddUser("Other"));

        var result = await new ResolveReportCommandHandler(_store, _store)
            .Handle(new ResolveReportCommand(_store.Reports[0].Id, null, RemoveListing: true), CancellationToken.None);

        Assert.Equal(ErrorType.Failure, result.ErrorType);
        Assert.Equal(ReportStatus.Open, _store.Reports[0].Status);
    }

    private Task<Result> Block(Guid userId) =>
        new BlockUserCommandHandler(_store, _store).Handle(new BlockUserCommand(_caller, userId), CancellationToken.None);

    private Task<Result> Report(ReportTargetType type, Guid target) =>
        new CreateReportCommandHandler(_store, _store, _store)
            .Handle(new CreateReportCommand(_caller, type, target, ReportReason.Fraud, " looks fake "), CancellationToken.None);

    private sealed class Store : IUserBlockRepository, IReportRepository, IUserDirectory, IProductLookup, IListingModeration
    {
        private readonly Dictionary<Guid, UserDirectoryEntry> _users = [];
        private readonly Dictionary<Guid, ProductOwnerInfo> _listings = [];

        public List<UserBlock> Blocks { get; } = [];
        public List<Report> Reports { get; } = [];
        public List<Guid> RemovedListings { get; } = [];

        public Guid AddUser(string name, Guid? id = null)
        {
            var userId = id ?? Guid.NewGuid();
            _users[userId] = new UserDirectoryEntry(userId, "Seller", name, null);
            return userId;
        }

        public Guid AddListing(Guid owner, string title)
        {
            var id = Guid.NewGuid();
            _listings[id] = new ProductOwnerInfo(owner, "Seller", title, IsActive: true);
            return id;
        }

        public Task<UserBlock?> GetAsync(Guid blockerId, Guid blockedId, CancellationToken ct = default) =>
            Task.FromResult(Blocks.FirstOrDefault(b => b.BlockerId == blockerId && b.BlockedId == blockedId));

        public Task<IReadOnlyList<UserBlock>> GetByBlockerAsync(Guid blockerId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<UserBlock>>(Blocks.Where(b => b.BlockerId == blockerId).ToList());

        public void Add(UserBlock block) => Blocks.Add(block);
        public void Remove(UserBlock block) => Blocks.Remove(block);

        public Task<Report?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
            Task.FromResult(Reports.FirstOrDefault(r => r.Id == id));

        public Task<Report?> GetOpenAsync(Guid reporterId, ReportTargetType targetType, Guid targetId, CancellationToken ct = default) =>
            Task.FromResult(Reports.FirstOrDefault(r =>
                r.ReporterId == reporterId && r.TargetType == targetType && r.TargetId == targetId && r.Status == ReportStatus.Open));

        public void Add(Report report) => Reports.Add(report);
        public Task SaveChangesAsync(CancellationToken ct = default) => Task.CompletedTask;

        public Task<UserDirectoryEntry?> GetAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult(_users.GetValueOrDefault(userId));

        public Task<ProductOwnerInfo?> GetOwnerInfoAsync(Guid productId, CancellationToken ct = default) =>
            Task.FromResult(_listings.GetValueOrDefault(productId));

        public Task RemoveAsync(Guid productId, CancellationToken ct = default)
        {
            RemovedListings.Add(productId);
            return Task.CompletedTask;
        }
    }
}
