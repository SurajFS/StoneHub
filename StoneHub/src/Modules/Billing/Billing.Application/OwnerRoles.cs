namespace Billing.Application;

// The roles that have a plan. Buyers and admins never get a subscription row.
internal static class OwnerRoles
{
    private static readonly string[] Names = ["Seller", "Wholesaler"];

    public static bool Contains(string role) => Names.Contains(role, StringComparer.OrdinalIgnoreCase);
}
