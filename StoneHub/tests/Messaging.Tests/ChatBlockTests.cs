using Messaging.Application;
using Messaging.Domain;
using SharedKernel;
using Xunit;

namespace Messaging.Tests;

public sealed class ChatBlockTests
{
    private readonly FakeMessagingStore _store = new();
    private readonly FakeDirectory _directory = new();

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Block_StopsNewChats_WhicheverSideMadeIt(bool buyerBlocks)
    {
        var (buyer, seller) = (_directory.AddUser("Buyer"), _directory.AddUser("Seller"));
        var listing = _directory.AddListing(seller);
        var blocks = new FakeBlockList(buyerBlocks ? (buyer, seller) : (seller, buyer));

        var result = await new StartConversationCommandHandler(_store, _directory, _directory, new FakeEntitlements(), blocks)
            .Handle(new StartConversationCommand(buyer, listing), CancellationToken.None);

        Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task Block_StopsMessagesInAnExistingChat_BothWays()
    {
        var (buyer, seller) = (Guid.NewGuid(), Guid.NewGuid());
        var chat = StartChat(buyer, seller);
        var handler = new SendMessageCommandHandler(_store, _store, new FakeEntitlements(), new FakeBlockList((buyer, seller)));

        foreach (var sender in new[] { buyer, seller })
        {
            var result = await handler.Handle(
                new SendMessageCommand(chat.Id, sender, MessageKind.Text, "Hello", null), CancellationToken.None);
            Assert.Equal(ErrorType.Forbidden, result.ErrorType);
        }

        Assert.Empty(_store.Messages);
    }

    // The fake store returns random counterpart ids, so this one uses a scripted row.
    [Fact]
    public async Task BlockedPerson_LeavesTheBlockersListOnly()
    {
        var (buyer, seller) = (Guid.NewGuid(), Guid.NewGuid());
        var blocks = new FakeBlockList((buyer, seller));

        Assert.Empty(await List(buyer, seller, blocks));
        Assert.Single(await List(seller, buyer, blocks));
    }

    private static Task<IReadOnlyList<Messaging.Application.Dtos.ConversationDto>> List(Guid caller, Guid other, FakeBlockList blocks) =>
        new GetConversationsQueryHandler(new OneRow(other), new FakeEntitlements(), blocks)
            .Handle(new GetConversationsQuery(caller), CancellationToken.None);

    private Conversation StartChat(Guid buyer, Guid seller)
    {
        var chat = Conversation.Start(buyer, "Buyer", null, seller, "Seller", null, null, null);
        _store.Add(chat);
        return chat;
    }

    private sealed class OneRow(Guid counterpartId) : IMessagingQueryService
    {
        public Task<IReadOnlyList<Messaging.Application.Dtos.ConversationDto>> GetConversationsAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<Messaging.Application.Dtos.ConversationDto>>(
                [new(Guid.NewGuid(), counterpartId, "Other", null, null, null, "Hi", null, 0)]);

        public Task<IReadOnlyList<Messaging.Application.Dtos.MessageDto>> GetMessagesAsync(
            Guid conversationId, DateTimeOffset? since, int limit, CancellationToken ct = default) =>
            throw new NotSupportedException();
    }
}
