using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace Nexid.AspNetCore.ResourceServer;

/// <summary>The access token must carry every one of these scopes (space-separated <c>scope</c> or <c>scp</c> claims).</summary>
public sealed class ScopeRequirement(IReadOnlyList<string> scopes) : AuthorizationHandler<ScopeRequirement>, IAuthorizationRequirement
{
    public IReadOnlyList<string> Scopes { get; } = scopes;

    public static ISet<string> Granted(ClaimsPrincipal user) =>
        user.FindAll(c => c.Type is "scope" or "scp").SelectMany(c => c.Value.Split(' ', StringSplitOptions.RemoveEmptyEntries)).ToHashSet(StringComparer.Ordinal);

    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ScopeRequirement requirement)
    {
        var granted = Granted(context.User);
        if (requirement.Scopes.All(granted.Contains)) context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
