using SharedKernel;

namespace Moderation.Domain;

// A user flagging a listing or another user for an admin to review. The target's title or name is
// copied when the report is made, so the report still makes sense after the target changes.
public sealed class Report : AggregateRoot<Guid>
{
    // Null once the reporter has deleted their account; the report itself is kept.
    public Guid? ReporterId { get; private set; }
    public ReportTargetType TargetType { get; private set; }
    public Guid TargetId { get; private set; }
    // The listing's owner, or the reported user.
    public Guid ReportedUserId { get; private set; }
    public string TargetLabel { get; private set; } = string.Empty;
    public ReportReason Reason { get; private set; }
    public string? Details { get; private set; }
    public ReportStatus Status { get; private set; }
    public string? ResolutionNote { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ResolvedAt { get; private set; }

    private Report() { }

    private Report(
        Guid id, Guid reporterId, ReportTargetType targetType, Guid targetId, Guid reportedUserId,
        string targetLabel, ReportReason reason, string? details) : base(id)
    {
        ReporterId = reporterId;
        TargetType = targetType;
        TargetId = targetId;
        ReportedUserId = reportedUserId;
        TargetLabel = targetLabel;
        Reason = reason;
        Details = details;
        Status = ReportStatus.Open;
        CreatedAt = DateTimeOffset.UtcNow;
    }

    public static Result<Report> Create(
        Guid reporterId, ReportTargetType targetType, Guid targetId, Guid reportedUserId,
        string targetLabel, ReportReason reason, string? details) =>
        reporterId == reportedUserId
            ? Result.Failure<Report>("You can't report yourself.")
            : Result.Success(new Report(
                Guid.NewGuid(), reporterId, targetType, targetId, reportedUserId, targetLabel, reason,
                string.IsNullOrWhiteSpace(details) ? null : details.Trim()));

    public Result Resolve(string? note, DateTimeOffset now)
    {
        if (Status == ReportStatus.Resolved)
            return Result.Conflict("This report is already resolved.");

        Status = ReportStatus.Resolved;
        ResolutionNote = string.IsNullOrWhiteSpace(note) ? null : note.Trim();
        ResolvedAt = now;
        return Result.Success();
    }
}
