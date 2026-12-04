using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace Nexid.Authz.Client.AspNetCore;

/// <summary>
/// "The caller may <see cref="Action"/> the <see cref="ResourceType"/> whose id is in route value
/// <see cref="IdRouteValue"/>". Without an id the type itself is the resource (id <c>*</c>), e.g. for create.
/// </summary>
public sealed record AccessRequirementAspNetCore(string Action, string ResourceType, string? IdRouteValue = "id") : IAuthorizationRequirement;

/// <summary>Resource passed explicitly: <c>authorization.AuthorizeAsync(User, new ResourceModel("document", id), new AccessRequirementAspNetCore("read", "document"))</c>.</summary>
public sealed class AccessRequirementHandlerAspNetCore(IAuthzClient client) : AuthorizationHandler<AccessRequirementAspNetCore>
{
    public const string DecisionItem = "nexid.authz.decision";

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, AccessRequirementAspNetCore requirement)
    {
        var subject = AccessSubjectsAspNetCore.From(context.User);
        if (subject is null) return;
        var http = context.Resource as HttpContext;
        var resource = context.Resource as ResourceModel ?? AccessSubjectsAspNetCore.ResourceOf(requirement, http);
        var decision = await client.EvaluateAsync(new AccessRequestModel(subject, new AccessActionModel(requirement.Action), resource),
            http?.RequestAborted ?? CancellationToken.None);
        if (http is not null) http.Items[DecisionItem] = decision;
        if (decision.Decision) context.Succeed(requirement);
    }
}

public static class AccessSubjectsAspNetCore
{
    /// <summary>
    /// <c>user:{sub}</c> for user tokens, <c>client:{client_id}</c> for client-credentials tokens (no <c>sub</c> or
    /// <c>sub == client_id</c>). <c>tenant_id</c> and <c>groups</c> are passed as subject properties.
    /// </summary>
    public static SubjectModel? From(ClaimsPrincipal user)
    {
        if (user.Identity?.IsAuthenticated != true) return null;
        var sub = user.FindFirstValue("sub") ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        var clientId = user.FindFirstValue("client_id") ?? user.FindFirstValue("azp");
        var properties = new Dictionary<string, object?>();
        if (user.FindFirstValue("tenant_id") is { } tenant) properties["tenant_id"] = tenant;
        var groups = user.FindAll("groups").Select(c => c.Value).ToList();
        if (groups.Count > 0) properties["groups"] = groups;
        if (sub is not null && sub != clientId) return new SubjectModel("user", sub, properties.Count > 0 ? properties : null);
        return clientId is null ? null : new SubjectModel("client", clientId, properties.Count > 0 ? properties : null);
    }

    public static ResourceModel ResourceOf(AccessRequirementAspNetCore requirement, HttpContext? http)
    {
        var id = requirement.IdRouteValue is { } name && http?.GetRouteValue(name)?.ToString() is { Length: > 0 } value ? value : "*";
        return new ResourceModel(requirement.ResourceType, id);
    }
}

/// <summary>Minimal-API endpoint filter: 401 without a user, 403 (problem+json) on deny; the decision is in <c>HttpContext.Items</c>.</summary>
public sealed class AccessFilterAspNetCore(AccessRequirementAspNetCore requirement) : IEndpointFilter
{
    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var http = context.HttpContext;
        var subject = AccessSubjectsAspNetCore.From(http.User);
        if (subject is null) return Results.Unauthorized();
        var client = http.RequestServices.GetRequiredService<IAuthzClient>();
        var decision = await client.EvaluateAsync(
            new AccessRequestModel(subject, new AccessActionModel(requirement.Action), AccessSubjectsAspNetCore.ResourceOf(requirement, http)), http.RequestAborted);
        http.Items[AccessRequirementHandlerAspNetCore.DecisionItem] = decision;
        return decision.Decision
            ? await next(context)
            : Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Access denied",
                detail: $"{requirement.Action} on {requirement.ResourceType} is not allowed.",
                extensions: new Dictionary<string, object?> { ["decision_id"] = decision.Context?.Id });
    }
}

public static class AccessEndpointExtensionsAspNetCore
{
    /// <summary><c>app.MapGet("/documents/{id}", …).RequireAccess("read", "document")</c>.</summary>
    public static TBuilder RequireAccess<TBuilder>(this TBuilder builder, string action, string resourceType, string? idRouteValue = "id")
        where TBuilder : IEndpointConventionBuilder =>
        builder.AddEndpointFilter(new AccessFilterAspNetCore(new AccessRequirementAspNetCore(action, resourceType, idRouteValue)));

    /// <summary>The decision made for this request by <see cref="AccessFilterAspNetCore"/> or <see cref="AccessRequirementHandlerAspNetCore"/>.</summary>
    public static AccessDecisionModel? GetAccessDecision(this HttpContext http) => http.Items[AccessRequirementHandlerAspNetCore.DecisionItem] as AccessDecisionModel;
}
