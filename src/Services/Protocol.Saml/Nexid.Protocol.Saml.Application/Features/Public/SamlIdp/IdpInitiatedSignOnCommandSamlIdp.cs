using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>GET <c>/saml/{tenant}/sso/init/{appId:guid}</c>: IdP-initiated single sign-on.</summary>
public sealed record IdpInitiatedSignOnCommandSamlIdp(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, Guid ApplicationId, string? RelayState, SessionFactsContracts? Session) : ICommandCqrs<SsoOutcomeContracts>;
