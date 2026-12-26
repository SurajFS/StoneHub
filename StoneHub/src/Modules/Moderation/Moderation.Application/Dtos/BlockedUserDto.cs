namespace Moderation.Application.Dtos;

public sealed record BlockedUserDto(Guid UserId, string Name, DateTimeOffset BlockedAt);
