using Moderation.Application.Dtos;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application;

public interface IReportQueryService
{
    // Oldest first, so the queue is worked in order.
    Task<PagedResult<ReportDto>> GetAsync(ReportStatus status, int page, int pageSize, CancellationToken ct = default);
}
