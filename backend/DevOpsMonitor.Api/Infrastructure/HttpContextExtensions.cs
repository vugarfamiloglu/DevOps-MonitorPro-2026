using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace DevOpsMonitor.Api;

public static class HttpContextExtensions
{
    public static Guid GetUserId(this HttpContext ctx)
    {
        var sub = ctx.User.FindFirst(JwtRegisteredClaimNames.Sub)?.Value
               ?? ctx.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return Guid.TryParse(sub, out var id)
            ? id
            : throw new UnauthorizedAccessException("missing user id in token");
    }

    public static string GetUserRole(this HttpContext ctx) =>
        ctx.User.FindFirst("role")?.Value ?? ctx.User.FindFirst(ClaimTypes.Role)?.Value ?? "developer";

    public static bool IsAdmin(this HttpContext ctx) => ctx.GetUserRole() == "admin";
}
