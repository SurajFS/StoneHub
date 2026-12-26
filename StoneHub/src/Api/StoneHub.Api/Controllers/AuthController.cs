using System.Security.Claims;
using Identity.Application.Account;
using Identity.Application.Admin;
using Identity.Application.Auth;
using Identity.Application.Buyers;
using Identity.Application.Profile;
using Identity.Application.Sellers;
using Identity.Application.Wholesalers;
using Identity.Domain;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using StoneHub.Api.RateLimiting;

namespace StoneHub.Api.Controllers;

[ApiController]
[Route("api/v1/auth")]
public sealed class AuthController(IMediator mediator, IConfiguration configuration) : ControllerBase
{
    // Deliberately not self-service: admin accounts are created by whoever holds the bootstrap
    // secret (an env var / user-secret, never committed — see appsettings.json), not through
    // open registration like Buyer/Seller/Wholesaler.
    [HttpPost("register/admin")]
    public async Task<IActionResult> RegisterAdmin(
        RegisterAdminRequest request, [FromHeader(Name = "X-Admin-Bootstrap-Secret")] string? bootstrapSecret, CancellationToken ct)
    {
        var expectedSecret = configuration["Admin:BootstrapSecret"];
        if (string.IsNullOrEmpty(expectedSecret) || bootstrapSecret != expectedSecret)
            return Forbid();

        var result = await mediator.Send(
            new RegisterAdminCommand(request.Email, request.Password, request.DisplayName), ct);
        return result.ToActionResult();
    }

    [HttpPost("register/seller")]
    public async Task<IActionResult> RegisterSeller(RegisterSellerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new RegisterSellerCommand(
                request.Email,
                request.Password,
                request.CompanyName,
                request.Address,
                request.City,
                request.State,
                request.Phone,
                request.WhatsAppNumber),
            ct);

        return result.ToActionResult();
    }

    [HttpPost("register/wholesaler")]
    public async Task<IActionResult> RegisterWholesaler(RegisterWholesalerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new RegisterWholesalerCommand(
                request.Email,
                request.Password,
                request.BusinessName,
                request.Address,
                request.City,
                request.State,
                request.Phone,
                request.WhatsAppNumber),
            ct);

        return result.ToActionResult();
    }

    [HttpPost("register/buyer")]
    public async Task<IActionResult> RegisterBuyer(RegisterBuyerRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new RegisterBuyerCommand(
                request.Email, request.Password, request.DisplayName, request.BuyerType, request.Address, request.City),
            ct);

        return result.ToActionResult();
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(
        LoginRequest request, [FromServices] LoginAttemptLimiter attempts, CancellationToken ct)
    {
        if (!attempts.TryAcquire(request.Email, HttpContext.Connection.RemoteIpAddress?.ToString()))
            return Problem(
                statusCode: StatusCodes.Status429TooManyRequests,
                title: "Too many requests.",
                detail: "Too many attempts. Try again in 15 minutes.");

        var result = await mediator.Send(new LoginCommand(request.Email, request.Password), ct);
        return result.ToActionResult();
    }

    [HttpPost("refresh")]
    public async Task<IActionResult> Refresh(RefreshRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new RefreshTokenCommand(request.RefreshToken), ct);
        return result.ToActionResult();
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout(RefreshRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new LogoutCommand(request.RefreshToken), ct);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var result = await mediator.Send(new GetMeQuery(CallerUserId), ct);
        return result.ToActionResult();
    }

    [Authorize]
    [HttpPut("me")]
    public async Task<IActionResult> UpdateMe(UpdateProfileRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(
            new UpdateProfileCommand(
                CallerUserId,
                request.Name,
                request.Address,
                request.City,
                request.State,
                request.Phone,
                request.WhatsAppNumber,
                request.AvatarUrl),
            ct);

        return result.ToActionResult();
    }

    // Permanent. POST rather than DELETE because it carries the password in its body.
    [Authorize]
    [EnableRateLimiting(RateLimitPolicies.AccountDeletion)]
    [HttpPost("me/delete")]
    public async Task<IActionResult> DeleteMe(DeleteAccountRequest request, CancellationToken ct)
    {
        var result = await mediator.Send(new DeleteAccountCommand(CallerUserId, request.Password), ct);
        return result.IsSuccess ? NoContent() : result.ToActionResult();
    }

    // One-off after the structured-address deploy: attaches an Address to legacy profiles whose
    // free-text city/state exactly matches a district. Safe to re-run; returns matched/unmatched.
    [Authorize(Roles = "Admin")]
    [HttpPost("admin/profiles/address-backfill")]
    public async Task<IActionResult> BackfillProfileAddresses(CancellationToken ct) =>
        (await mediator.Send(new BackfillProfileAddressesCommand(), ct)).ToActionResult();

    // Data-quality report: profiles still on free text, and owners missing street / PIN.
    [Authorize(Roles = "Admin")]
    [HttpGet("admin/profiles/address-issues")]
    public async Task<IActionResult> GetProfileAddressIssues(
        [FromQuery] string? role, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        (await mediator.Send(new GetProfileAddressIssuesQuery(role, page, pageSize), ct)).ToActionResult();

    private Guid CallerUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}

public sealed record RegisterAdminRequest(string Email, string Password, string DisplayName);

// Address is the structured location (current clients). City/State are the legacy free-text
// fields that installed APKs still send. They're used only when Address is absent.
public sealed record RegisterSellerRequest(
    string Email,
    string Password,
    string CompanyName,
    string Phone,
    string? WhatsAppNumber,
    ProfileAddressInput? Address = null,
    string? City = null,
    string? State = null);

public sealed record RegisterWholesalerRequest(
    string Email,
    string Password,
    string BusinessName,
    string Phone,
    string? WhatsAppNumber,
    ProfileAddressInput? Address = null,
    string? City = null,
    string? State = null);

public sealed record RegisterBuyerRequest(
    string Email,
    string Password,
    string DisplayName,
    BuyerType BuyerType,
    ProfileAddressInput? Address = null,
    string? City = null);

public sealed record UpdateProfileRequest(
    string Name,
    ProfileAddressInput? Address,
    string? City,
    string? State,
    string? Phone,
    string? WhatsAppNumber,
    string? AvatarUrl);

public sealed record DeleteAccountRequest(string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record RefreshRequest(string RefreshToken);
