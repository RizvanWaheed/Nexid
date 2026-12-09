using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Nexid.Protocols.OpenIddict.Audiences;

/// <summary>
/// Validates <c>resource</c> parameters (RFC 8707) against the client's permitted resources — strict: an unknown or
/// unpermitted resource is <c>invalid_target</c>. Authorization requests may name several resources; token requests
/// name at most one (one audience per token). OpenIddict's static resource validation is turned off in favour of this
/// handler, because Nexid's resources are defined per organisation.
/// </summary>
public sealed class ValidateResourceHandlerAudiences(IOpenIddictApplicationManager applications) :
    IOpenIddictServerHandler<ValidateAuthorizationRequestContext>, IOpenIddictServerHandler<ValidateTokenRequestContext>
{
    public static OpenIddictServerHandlerDescriptor AuthorizationDescriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateAuthorizationRequestContext>()
            .UseScopedHandler<ValidateResourceHandlerAudiences>()
            .SetOrder(100_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    public static OpenIddictServerHandlerDescriptor TokenDescriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateTokenRequestContext>()
            .UseScopedHandler<ValidateResourceHandlerAudiences>()
            .SetOrder(100_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    public async ValueTask HandleAsync(ValidateAuthorizationRequestContext context)
    {
        var requested = context.Request.GetResources().ToList();
        if (requested.Count == 0) return;
        var permitted = await PermittedAsync(applications, context.ClientId, context.CancellationToken);
        if (ResourceSelectionAudiences.ValidateAuthorization(requested, permitted) is { } failure)
            context.Reject(error: failure.Error, description: failure.Description);
    }

    public async ValueTask HandleAsync(ValidateTokenRequestContext context)
    {
        var requested = Targets(context.Request);
        if (context.Request.IsTokenExchangeGrantType() && requested.Count == 0)
        {
            context.Reject(error: ResourceGrantAudiences.InvalidTarget, description: "Name the API the exchanged token is for with resource=.");
            return;
        }
        if (requested.Count == 0) return;
        if (requested.Count > 1)
        {
            context.Reject(error: ResourceGrantAudiences.InvalidTarget, description: "Ask for one resource per token: each access token has a single audience.");
            return;
        }
        var permitted = await PermittedAsync(applications, context.ClientId, context.CancellationToken);
        if (ResourceSelectionAudiences.ValidateAuthorization(requested, permitted) is { } failure)
            context.Reject(error: failure.Error, description: failure.Description);
    }

    /// <summary>
    /// The APIs a token request names: <c>resource</c> parameters, and for token exchange also <c>audience</c> parameters
    /// (RFC 8693 §2.1), which Nexid treats as resource identifiers.
    /// </summary>
    public static List<string> Targets(OpenIddictRequest request)
    {
        var targets = request.GetResources().ToList();
        if (request.IsTokenExchangeGrantType()) targets.AddRange(request.GetAudiences());
        return targets.Select(t => ResourceGrantAudiences.Normalize(t) ?? t).Distinct(StringComparer.Ordinal).ToList();
    }

    /// <summary>The client's permitted resources (identifier → accepted scopes), from its OpenIddict application.</summary>
    public static async Task<IReadOnlyDictionary<string, IReadOnlyList<string>>> PermittedAsync(IOpenIddictApplicationManager applications, string? clientId,
        CancellationToken ct)
    {
        if (string.IsNullOrEmpty(clientId) || await applications.FindByClientIdAsync(clientId, ct) is not { } application)
            return ResourceGrantAudiences.Parse(null);
        var settings = await applications.GetSettingsAsync(application, ct);
        return ResourceGrantAudiences.Parse(settings.TryGetValue(ResourceGrantAudiences.SettingKey, out var json) ? json : null);
    }
}
