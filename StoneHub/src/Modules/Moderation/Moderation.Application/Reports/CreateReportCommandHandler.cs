using Catalog.Application;
using Identity.Application;
using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Reports;

public sealed class CreateReportCommandHandler(
    IReportRepository reports,
    IProductLookup productLookup,
    IUserDirectory userDirectory) : IRequestHandler<CreateReportCommand, Result>
{
    public async Task<Result> Handle(CreateReportCommand request, CancellationToken ct)
    {
        if (await reports.GetOpenAsync(request.ReporterId, request.TargetType, request.TargetId, ct) is not null)
            return Result.Success();

        Guid reportedUserId;
        string label;
        if (request.TargetType == ReportTargetType.Listing)
        {
            var listing = await productLookup.GetOwnerInfoAsync(request.TargetId, ct);
            if (listing is null)
                return Result.NotFound("Listing not found.");
            (reportedUserId, label) = (listing.OwnerId, listing.Title);
        }
        else
        {
            var user = await userDirectory.GetAsync(request.TargetId, ct);
            if (user is null)
                return Result.NotFound("User not found.");
            (reportedUserId, label) = (user.UserId, user.Name);
        }

        var report = Report.Create(
            request.ReporterId, request.TargetType, request.TargetId, reportedUserId, label, request.Reason, request.Details);
        if (report.IsFailure)
            return report;

        reports.Add(report.Value);
        await reports.SaveChangesAsync(ct);
        return Result.Success();
    }
}
