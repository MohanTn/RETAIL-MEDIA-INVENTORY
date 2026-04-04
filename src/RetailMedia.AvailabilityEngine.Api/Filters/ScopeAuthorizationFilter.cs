using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using RetailMedia.AvailabilityEngine.Core.Interfaces.Services;

namespace RetailMedia.AvailabilityEngine.Api.Filters;

[AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
public class RequireScopeAttribute : Attribute
{
    public string[] RequiredScopes { get; }
    public RequireScopeAttribute(params string[] scopes) => RequiredScopes = scopes;
}

public class ScopeAuthorizationFilter : IAsyncActionFilter
{
    private readonly ITenantContext _tenantContext;

    public ScopeAuthorizationFilter(ITenantContext tenantContext) => _tenantContext = tenantContext;

    public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var requireScope = context.ActionDescriptor.EndpointMetadata
            .OfType<RequireScopeAttribute>()
            .FirstOrDefault();

        if (requireScope != null)
        {
            var missingScopes = requireScope.RequiredScopes.Where(s => !_tenantContext.HasScope(s)).ToArray();
            if (missingScopes.Length > 0)
            {
                context.Result = new ObjectResult(new
                {
                    type = "https://httpstatuses.com/403",
                    title = "Forbidden",
                    status = 403,
                    detail = $"Required scope(s): {string.Join(", ", missingScopes)}"
                })
                { StatusCode = 403 };
                return;
            }
        }

        await next();
    }
}
