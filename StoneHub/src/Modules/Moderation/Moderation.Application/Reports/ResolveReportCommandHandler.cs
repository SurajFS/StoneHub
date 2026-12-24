using Catalog.Application;
using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Reports;

public sealed class ResolveReportCommandHandler(IReportRepository reports, IListingModeration listings)
    : IRequestHandler<ResolveReportCommand, Result>
{
    public async Task<Result> Handle(ResolveReportCommand request, CancellationToken ct)
    {
        var report = await reports.GetByIdAsync(request.ReportId, ct);
        if (report is null)
            return Result.NotFound("Report not found.");
        if (request.RemoveListing && report.TargetType != ReportTargetType.Listing)
            return Result.Failure("Only a listing report can remove a listing.");

        var resolved = report.Resolve(request.Note, DateTimeOffset.UtcNow);
        if (resolved.IsFailure)
            return resolved;

        // Removal first: if it fails, the report stays open and can be retried.
        if (request.RemoveListing)
            await listings.RemoveAsync(report.TargetId, ct);

        await reports.SaveChangesAsync(ct);
        return Result.Success();
    }
}
