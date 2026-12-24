using MediatR;
using SharedKernel;

namespace Moderation.Application.Reports;

// RemoveListing takes the reported listing down as part of closing the report.
public sealed record ResolveReportCommand(Guid ReportId, string? Note, bool RemoveListing) : IRequest<Result>;
