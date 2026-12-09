using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Nexid.AspNetCore.ResourceServer;

/// <summary>
/// A request refused for missing scopes answers 403 with <c>error="insufficient_scope"</c>, the scopes needed and the
/// metadata URL, so an MCP client can ask the user for more (step-up). Every other outcome is ASP.NET Core's default.
/// </summary>
public sealed class ScopeChallengeResultHandler(IOptions<NexidResourceServerOptions> options) : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler fallback = new();

    public Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult result)
    {
        if (result.Forbidden && result.AuthorizationFailure?.FailedRequirements.OfType<ScopeRequirement>().ToList() is { Count: > 0 } missing)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            context.Response.Headers.WWWAuthenticate = BearerChallenge.InsufficientScope(ResourceIdentifier.MetadataUrl(options.Value.Resource),
                missing.SelectMany(r => r.Scopes).Distinct(StringComparer.Ordinal));
            return Task.CompletedTask;
        }
        return fallback.HandleAsync(next, context, policy, result);
    }
}
