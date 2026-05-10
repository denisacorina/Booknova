namespace Booknova.Api.Middleware;

public sealed class TenantMiddleware(RequestDelegate next)
{
    private static readonly string[] _publicPaths =
        ["/api/auth/", "/swagger", "/hubs/", "/health"];

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path.Value ?? "";
        var isPublic = _publicPaths.Any(p =>
            path.StartsWith(p, StringComparison.OrdinalIgnoreCase));

        if (!isPublic && !context.Request.Headers.ContainsKey("X-Tenant-Id"))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "X-Tenant-Id header is required" });
            return;
        }

        await next(context);
    }
}
