using Microsoft.AspNetCore.Authorization;

namespace ArchKata.Api.Authorization;

/// <summary>
/// Authorization attribute to require admin role.
/// </summary>
public class RequireAdminAttribute : AuthorizeAttribute
{
    public RequireAdminAttribute()
    {
        Roles = "Admin";
    }
}
