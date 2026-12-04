using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>GET | POST <c>/saml/{tenant}/sso</c>: Process an AuthnRequest for the current browser session.</summary>
public sealed record SingleSignOnCommandSamlIdp(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, SamlEnvelopeContracts Envelope, DateTimeOffset ReceivedAt, SessionFactsContracts? Session) : ICommandCqrs<SsoOutcomeContracts>;
