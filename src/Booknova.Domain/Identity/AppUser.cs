using Microsoft.AspNetCore.Identity;

namespace Booknova.Domain.Identity;

public class AppUser : IdentityUser<Guid>
{
    public Guid? TenantId { get; private set; }
    public string FirstName { get; private set; } = string.Empty;
    public string LastName { get; private set; } = string.Empty;
    public string? AvatarUrl { get; private set; }
    public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
    public bool IsActive { get; private set; } = true;

    protected AppUser() { }

    public AppUser(string firstName, string lastName, string email)
    {
        FirstName = firstName;
        LastName = lastName;
        Email = email;
        UserName = email;
    }

    public void AssignTenant(Guid tenantId) => TenantId = tenantId;

    public void UpdateProfile(string firstName, string lastName, string? avatarUrl = null)
    {
        FirstName = firstName;
        LastName = lastName;
        if (avatarUrl is not null) AvatarUrl = avatarUrl;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;

    public string FullName => $"{FirstName} {LastName}";
}
