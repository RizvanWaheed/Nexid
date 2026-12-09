using System.Collections.Immutable;
using Microsoft.Extensions.Configuration;
using OpenIddict.Abstractions;
using OpenIddict.Server;
using static OpenIddict.Server.OpenIddictServerEvents;

namespace Nexid.Protocols.OpenIddict.Audiences;

/// <summary>
/// Adds to the discovery documents (<c>openid-configuration</c> and <c>oauth-authorization-server</c>):
/// <c>protected_resources</c> (RFC 9728 §4: Nexid's own APIs; organisations' API resources are not listed, the document
/// is the same for all of them), <c>registration_endpoint</c> (RFC 7591) and <c>client_id_metadata_document_supported</c>
/// (client ID metadata documents), following <c>Nexid:OAuth:Registration</c>, and the CIBA endpoint and capabilities
/// (<c>Nexid:OAuth:Ciba</c>).
/// </summary>
public sealed class ConfigurationMetadataHandlerAudiences(IConfiguration configuration) : IOpenIddictServerHandler<HandleConfigurationRequestContext>
{
    public static OpenIddictServerHandlerDescriptor Descriptor { get; } =
        OpenIddictServerHandlerDescriptor.CreateBuilder<HandleConfigurationRequestContext>()
            .UseSingletonHandler<ConfigurationMetadataHandlerAudiences>()
            .SetOrder(100_000)
            .SetType(OpenIddictServerHandlerType.Custom)
            .Build();

    public ValueTask HandleAsync(HandleConfigurationRequestContext context)
    {
        if (context.Issuer is { } issuer)
        {
            var origin = issuer.AbsoluteUri.TrimEnd('/');
            context.Metadata["protected_resources"] = new OpenIddictParameter(NexidScopes.ProtectedResourcePaths.Select(p => (string?)(origin + p)).ToImmutableArray());
            var registration = configuration.GetSection("Nexid:OAuth:Registration");
            if (registration.GetValue("Enabled", true))
            {
                context.Metadata["registration_endpoint"] = origin + "/connect/register";
                if (registration.GetValue("ClientMetadataDocuments", true)) context.Metadata["client_id_metadata_document_supported"] = true;
            }
            if (configuration.GetSection("Nexid:OAuth:Ciba").GetValue("Enabled", true))
            {
                // OpenID Connect CIBA Core §4: poll and ping delivery, user codes, unsigned requests.
                context.Metadata["backchannel_authentication_endpoint"] = origin + "/connect/ciba";
                context.Metadata["backchannel_token_delivery_modes_supported"] = new OpenIddictParameter(ImmutableArray.Create<string?>("poll", "ping"));
                context.Metadata["backchannel_user_code_parameter_supported"] = true;
            }
        }
        return ValueTask.CompletedTask;
    }
}
