using Microsoft.EntityFrameworkCore;
using Moderation.Domain;

namespace Moderation.Infrastructure.Persistence;

public sealed class ReportRepository(ModerationDbContext dbContext) : IReportRepository
{
    public Task<Report?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        dbContext.Reports.FirstOrDefaultAsync(r => r.Id == id, ct);

    public Task<Report?> GetOpenAsync(
        Guid reporterId, ReportTargetType targetType, Guid targetId, CancellationToken ct = default) =>
        dbContext.Reports.FirstOrDefaultAsync(
            r => r.ReporterId == reporterId && r.TargetType == targetType && r.TargetId == targetId
                 && r.Status == ReportStatus.Open, ct);

    public void Add(Report report) => dbContext.Reports.Add(report);

    public Task SaveChangesAsync(CancellationToken ct = default) => dbContext.SaveChangesAsync(ct);
}
