namespace Moderation.Domain;

public interface IReportRepository
{
    Task<Report?> GetByIdAsync(Guid id, CancellationToken ct = default);
    // So reporting the same thing twice doesn't queue it twice.
    Task<Report?> GetOpenAsync(Guid reporterId, ReportTargetType targetType, Guid targetId, CancellationToken ct = default);
    void Add(Report report);
    Task SaveChangesAsync(CancellationToken ct = default);
}
