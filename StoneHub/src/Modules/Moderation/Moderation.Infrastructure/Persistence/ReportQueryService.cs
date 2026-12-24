using Microsoft.EntityFrameworkCore;
using Moderation.Application;
using Moderation.Application.Dtos;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Infrastructure.Persistence;

public sealed class ReportQueryService(ModerationDbContext dbContext) : IReportQueryService
{
    private const int MaxPageSize = 100;

    public async Task<PagedResult<ReportDto>> GetAsync(
        ReportStatus status, int page, int pageSize, CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, MaxPageSize);

        var query = dbContext.Reports.AsNoTracking().Where(r => r.Status == status);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(r => r.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new ReportDto(
                r.Id, r.ReporterId, r.TargetType.ToString(), r.TargetId, r.ReportedUserId, r.TargetLabel,
                r.Reason.ToString(), r.Details, r.Status.ToString(), r.ResolutionNote, r.CreatedAt, r.ResolvedAt))
            .ToListAsync(ct);

        return new PagedResult<ReportDto>(items, total, page, pageSize);
    }
}
