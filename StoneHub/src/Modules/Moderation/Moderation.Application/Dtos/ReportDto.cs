namespace Moderation.Application.Dtos;

public sealed record ReportDto(
    Guid Id,
    Guid? ReporterId,
    string TargetType,
    Guid TargetId,
    Guid ReportedUserId,
    string TargetLabel,
    string Reason,
    string? Details,
    string Status,
    string? ResolutionNote,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ResolvedAt);
