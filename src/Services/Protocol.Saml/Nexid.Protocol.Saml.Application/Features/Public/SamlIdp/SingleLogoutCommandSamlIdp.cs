using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>GET | POST <c>/saml/{tenant}/slo</c>: Process a LogoutRequest or LogoutResponse in the logout chain.</summary>
public sealed record SingleLogoutCommandSamlIdp(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, SamlEnvelopeContracts Envelope) : ICommandCqrs<LogoutOutcomeContracts>;
