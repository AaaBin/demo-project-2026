using System.Security.Claims;

namespace ArchKata.Api.Middleware;

/// <summary>
/// Middleware to extract user information from cookie-based authentication.
/// This is a simplified authentication for the arch-kata system.
/// In production, integrate with a proper identity provider.
/// </summary>
public class UserAuthenticationMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<UserAuthenticationMiddleware> _logger;

    public UserAuthenticationMiddleware(RequestDelegate next, ILogger<UserAuthenticationMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Skip authentication for health check and Hangfire dashboard
        if (context.Request.Path.StartsWithSegments("/health") ||
            context.Request.Path.StartsWithSegments("/hangfire"))
        {
            await _next(context);
            return;
        }

        // Check for authentication cookie
        if (context.Request.Cookies.TryGetValue("ArchKataAuth", out var authCookie) && !string.IsNullOrEmpty(authCookie))
        {
            // Parse the cookie (format: "userId|isAdmin")
            // In production, this would be encrypted/signed JWT or session token
            var parts = authCookie.Split('|');
            if (parts.Length >= 2 && Guid.TryParse(parts[0], out var userId))
            {
                var claims = new List<Claim>
                {
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                    new Claim("user_id", userId.ToString())
                };

                // Check if admin
                if (bool.TryParse(parts[1], out var isAdmin) && isAdmin)
                {
                    claims.Add(new Claim(ClaimTypes.Role, "Admin"));
                }

                var identity = new ClaimsIdentity(claims, "Cookie");
                context.User = new ClaimsPrincipal(identity);
                
                _logger.LogDebug("Authenticated user {UserId}, Admin: {IsAdmin}", userId, isAdmin);
            }
            else
            {
                _logger.LogWarning("Invalid authentication cookie format");
                context.Response.StatusCode = 401;
                await context.Response.WriteAsJsonAsync(new { error = "Invalid authentication cookie" });
                return;
            }
        }
        else
        {
            _logger.LogWarning("No authentication cookie found for {Path}", context.Request.Path);
            context.Response.StatusCode = 401;
            await context.Response.WriteAsJsonAsync(new { error = "Unauthorized" });
            return;
        }

        await _next(context);
    }
}

/// <summary>
/// Extension method to add user authentication middleware.
/// </summary>
public static class UserAuthenticationMiddlewareExtensions
{
    public static IApplicationBuilder UseUserAuthentication(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<UserAuthenticationMiddleware>();
    }
}
