using MediatR;
using Moderation.Application.Dtos;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Reports;

public sealed record GetReportsQuery(ReportStatus Status, int Page, int PageSize) : IRequest<PagedResult<ReportDto>>;

public sealed class GetReportsQueryHandler(IReportQueryService reports)
    : IRequestHandler<GetReportsQuery, PagedResult<ReportDto>>
{
    public Task<PagedResult<ReportDto>> Handle(GetReportsQuery request, CancellationToken ct) =>
        reports.GetAsync(request.Status, request.Page, request.PageSize, ct);
}
