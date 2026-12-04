using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Clients;
using Nexid.Authz.Tenancy;

namespace Nexid.Authz.Hosting;

/// <summary>
/// Refuses the management and check APIs of a model the tenant has not enabled in its access-control profile
/// (403, <c>model_disabled</c>), and answers 503 when the profile cannot be determined. Internal APIs are not gated:
/// the decision point applies the profile itself.
/// </summary>
public sealed class ModelEnabledFilterHosting(string model) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        if (http.RequestServices.GetRequiredService<ITenantContextTenancy>().TenantId is not { } tenant) return await next(context);
        var profile = await http.RequestServices.GetRequiredService<TenantProfileClient>().GetAsync(tenant, http.RequestAborted);
        if (profile is null)
            return ApiResultsHosting.Problem(StatusCodes.Status503ServiceUnavailable, "profile_unavailable",
                "The tenant's access-control profile cannot be read right now.");
        if (!profile.EnabledModels.Contains(model, StringComparer.Ordinal))
            return ApiResultsHosting.Problem(StatusCodes.Status403Forbidden, "model_disabled",
                $"The {model} access-control model is not enabled for this tenant (PUT /v1/decision/profile).");
        return await next(context);
    }
}

public static class ModelEnabledExtensionsHosting
{
    /// <summary>Gates a route group on the tenant's access-control profile.</summary>
    public static RouteGroupBuilder RequireModel(this RouteGroupBuilder group, string model)
    {
        group.AddEndpointFilter(new ModelEnabledFilterHosting(model));
        return group;
    }
}
