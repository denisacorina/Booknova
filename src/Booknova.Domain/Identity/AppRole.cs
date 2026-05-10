using Microsoft.AspNetCore.Identity;

namespace Booknova.Domain.Identity;

public class AppRole : IdentityRole<Guid>
{
    public string? Description { get; set; }

    public AppRole() : base() { }
    public AppRole(string roleName) : base(roleName) { }

    public static class Names
    {
        public const string SuperAdmin = "SuperAdmin";
        public const string TenantAdmin = "TenantAdmin";
        public const string SalonManager = "SalonManager";
        public const string Employee = "Employee";
        public const string Receptionist = "Receptionist";
        public const string Client = "Client";
    }
}
