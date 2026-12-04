using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlFederation;

/// <summary>GET <c>/api/auth/saml/{idpId:guid}</c>: Start sign-in at an enterprise SAML identity provider.</summary>
public sealed record StartCommandSamlFederation(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, Guid IdentityProviderId, string ReturnUrl) : ICommandCqrs<(SamlOutboundContracts Outbound, SpChallengeStateContracts State)>;
