using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Messaging.Infrastructure.Persistence;

// Removes whole threads, for both sides: half a conversation would still describe the person
// who left.
public sealed class MessagingUserDataEraser(MessagingDbContext dbContext) : IUserDataEraser
{
    public async Task EraseAsync(Guid userId, CancellationToken ct = default)
    {
        var threads = dbContext.Conversations.Where(c => c.ParticipantAId == userId || c.ParticipantBId == userId);

        await dbContext.Messages.Where(m => threads.Any(c => c.Id == m.ConversationId)).ExecuteDeleteAsync(ct);
        await threads.ExecuteDeleteAsync(ct);
    }
}
