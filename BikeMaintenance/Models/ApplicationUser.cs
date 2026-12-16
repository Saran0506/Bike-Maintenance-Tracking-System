using Microsoft.AspNetCore.Identity;

namespace BikeMaintenance.Models;

/// <summary>
/// Represents an authenticated system user (Customer, Mechanic, or ServiceAdmin).
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;
    public string? Specialization { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Standard role names used for role-based authorization.
/// </summary>
public static class AppRoles
{
    public const string Customer = "Customer";
    public const string Mechanic = "Mechanic";
    public const string ServiceAdmin = "ServiceAdmin";

    public static readonly string[] All = [Customer, Mechanic, ServiceAdmin];
}
