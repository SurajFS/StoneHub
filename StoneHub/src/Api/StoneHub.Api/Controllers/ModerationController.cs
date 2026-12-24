using System.Security.Claims;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Moderation.Application.Blocks;
using Moderation.Application.Dtos;
using Moderation.Application.Reports;
using Moderation.Domain;
using SharedKernel;

namespace StoneHub.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/moderation")]
public sealed class ModerationController(IMediator mediator) : ControllerBase
{
    [HttpPost("reports")]
    public async Task<IActionResult> Report(CreateReportRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new CreateReportCommand(CallerUserId, request.TargetType, request.TargetId, request.Reason, request.Details), ct);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }

    [HttpGet("blocks")]
    public async Task<ActionResult<IReadOnlyList<BlockedUserDto>>> Blocks(CancellationToken ct) =>
        Ok(await mediator.Send(new GetBlockedUsersQuery(CallerUserId), ct));

    [HttpPut("blocks/{userId:guid}")]
    public async Task<IActionResult> Block(Guid userId, CancellationToken ct)
    {
        var result = await mediator.Send(new BlockUserCommand(CallerUserId, userId), ct);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }

    [HttpDelete("blocks/{userId:guid}")]
    public async Task<IActionResult> Unblock(Guid userId, CancellationToken ct)
    {
        var result = await mediator.Send(new UnblockUserCommand(CallerUserId, userId), ct);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }

    // The review queue. There's no admin app yet, so admins call these directly.
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/reports")]
    public async Task<ActionResult<PagedResult<ReportDto>>> Reports(
        [FromQuery] ReportStatus status = ReportStatus.Open, [FromQuery] int page = 1, [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await mediator.Send(new GetReportsQuery(status, page, pageSize), ct));

    [Authorize(Roles = "Admin")]
    [HttpPost("admin/reports/{id:guid}/resolve")]
    public async Task<IActionResult> Resolve(Guid id, ResolveReportRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new ResolveReportCommand(id, request.Note, request.RemoveListing), ct);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }

    private Guid CallerUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

public sealed record CreateReportRequest(ReportTargetType TargetType, Guid TargetId, ReportReason Reason, string? Details);

public sealed record ResolveReportRequest(string? Note, bool RemoveListing = false);
