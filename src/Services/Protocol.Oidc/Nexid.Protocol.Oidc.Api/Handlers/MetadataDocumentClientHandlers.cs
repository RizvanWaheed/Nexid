using System.Text.Json;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Auth.Tenancy;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Abstractions.OpenIddictConstants;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Nexid.Protocol.Oidc.Api.Handlers;

/// <summary>
/// Client ID metadata documents (the way MCP clients identify themselves): when an authorization request names an https
/// URL as client_id, the OAuth service registers the client from the document at that URL (or refreshes its copy) before
/// OpenIddict looks the client up. Runs before every built-in validation; any other client_id passes through untouched.
/// The organisation is the one the request names (<c>?tenant=</c>, an organisation hostname) or the configured default.
/// </summary>
public sealed class MetadataDocumentClientHandlers(IInternalJsonClientClientContracts internalClient, ITenantContextTenancy tenantContext,
    ILogger<MetadataDocumentClientHandlers> logger) : IOpenIddictServerHandler<ValidateAuthorizationRequestContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<ValidateAuthorizationRequestContext>()
            .UseScopedHandler<MetadataDocumentClientHandlers>()
            .SetOrder(int.MinValue + 50_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    public async ValueTask HandleAsync(ValidateAuthorizationRequestContext context)
    {
        var clientId = context.Request.ClientId;
        if (clientId is null || !clientId.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return;

        JsonElement? answer;
        try
        {
            answer = await internalClient.PostAsync(ServiceNames.OAuth, "/internal/oauth/client-metadata-documents",
                new { clientId, tenantId = tenantContext.Tenant?.Id }, context.CancellationToken);
        }
        catch (HttpRequestException ex)
        {
            logger.LogWarning(ex, "Client metadata document check for {ClientId} failed", clientId);
            context.Reject(Errors.ServerError, "The client could not be verified; try again later.");
            return;
        }

        if (answer is { } json && json.TryGetProperty("ok", out var ok) && ok.GetBoolean()) return;
        var error = answer is { } a && a.TryGetProperty("error", out var e) ? e.GetString() : null;
        var description = answer is { } b && b.TryGetProperty("description", out var d) ? d.GetString() : null;
        context.Reject(error ?? Errors.InvalidClient, description ?? "The client metadata document could not be used.");
    }
}
