using Identity.Application;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using SharedKernel;

namespace Identity.Infrastructure;

public sealed class IdentityService(
    UserManager<ApplicationUser> userManager,
    RoleManager<IdentityRole<Guid>> roleManager,
    IdentityModuleDbContext dbContext) : IIdentityService
{
    public async Task<Result<Guid>> CreateUserAsync(string email, string password, string role, CancellationToken ct = default)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return Result.Conflict<Guid>("An account with this email already exists.");

        var user = new ApplicationUser
        {
            Id = Guid.NewGuid(),
            UserName = email,
            Email = email
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return Result.Failure<Guid>(string.Join("; ", createResult.Errors.Select(e => e.Description)));

        if (!await roleManager.RoleExistsAsync(role))
            await roleManager.CreateAsync(new IdentityRole<Guid>(role));

        await userManager.AddToRoleAsync(user, role);

        return Result.Success(user.Id);
    }

    public async Task<Result<UserCredentials>> ValidateCredentialsAsync(string email, string password, CancellationToken ct = default)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user is null || !await userManager.CheckPasswordAsync(user, password))
            return Result.Unauthorized<UserCredentials>("Invalid email or password.");

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Buyer";

        return Result.Success(new UserCredentials(user.Id, user.Email!, role));
    }

    public async Task<Result<UserCredentials>> GetUserByIdAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.NotFound<UserCredentials>("User not found.");

        var roles = await userManager.GetRolesAsync(user);
        var role = roles.FirstOrDefault() ?? "Buyer";

        return Result.Success(new UserCredentials(user.Id, user.Email!, role));
    }

    public async Task<bool> CheckPasswordAsync(Guid userId, string password, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        return user is not null && await userManager.CheckPasswordAsync(user, password);
    }

    public async Task<Result> DeleteUserAsync(Guid userId, CancellationToken ct = default)
    {
        var user = await userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return Result.NotFound("User not found.");

        // UserManager saves through this same DbContext, so these go in one transaction with the user.
        dbContext.RemoveRange(await dbContext.SellerProfiles.Where(x => x.UserId == userId).ToListAsync(ct));
        dbContext.RemoveRange(await dbContext.WholesalerProfiles.Where(x => x.UserId == userId).ToListAsync(ct));
        dbContext.RemoveRange(await dbContext.BuyerProfiles.Where(x => x.UserId == userId).ToListAsync(ct));
        dbContext.RemoveRange(await dbContext.RefreshTokens.Where(x => x.UserId == userId).ToListAsync(ct));

        var deleted = await userManager.DeleteAsync(user);
        return deleted.Succeeded
            ? Result.Success()
            : Result.Failure(string.Join("; ", deleted.Errors.Select(e => e.Description)));
    }
}
