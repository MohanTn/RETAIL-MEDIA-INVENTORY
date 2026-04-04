using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;
using RetailMedia.AvailabilityEngine.EntityFramework.Services;

namespace RetailMedia.AvailabilityEngine.Api.Middleware;

public class TenantAuthMiddleware
{
    private static readonly string[] UnauthenticatedPaths = { "/health", "/health/ready", "/swagger", "/openapi" };
    private readonly RequestDelegate _next;

    public TenantAuthMiddleware(RequestDelegate next) => _next = next;

    public async Task InvokeAsync(HttpContext context, IApiKeyService apiKeyService, TenantContext tenantContext)
    {
        var path = context.Request.Path.Value ?? "";
        if (UnauthenticatedPaths.Any(p => path.StartsWith(p, StringComparison.OrdinalIgnoreCase)))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue("X-Api-Key", out var apiKeyValues) || apiKeyValues.Count == 0)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new { type = "https://httpstatuses.com/401", title = "Unauthorized", status = 401, detail = "X-Api-Key header is required." });
            return;
        }

        var validationResult = await apiKeyService.ValidateApiKeyAsync(apiKeyValues[0]!, context.RequestAborted);
        if (!validationResult.IsValid)
        {
            context.Response.StatusCode = 401;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsJsonAsync(new { type = "https://httpstatuses.com/401", title = "Unauthorized", status = 401, detail = "Invalid or expired API key." });
            return;
        }

        tenantContext.Initialize(validationResult.TenantId, validationResult.Scopes);
        await _next(context);
    }
}
