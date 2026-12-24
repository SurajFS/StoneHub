using MediatR;
using Moderation.Domain;
using SharedKernel;

namespace Moderation.Application.Reports;

public sealed record CreateReportCommand(
    Guid ReporterId, ReportTargetType TargetType, Guid TargetId, ReportReason Reason, string? Details)
    : IRequest<Result>;
