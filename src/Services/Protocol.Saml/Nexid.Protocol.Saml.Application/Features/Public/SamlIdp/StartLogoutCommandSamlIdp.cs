using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlIdp;

/// <summary>GET <c>/saml/{tenant}/slo/start</c>: Start single logout for the current session.</summary>
public sealed record StartLogoutCommandSamlIdp(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, Guid SessionId, string ReturnUrl) : ICommandCqrs<LogoutOutcomeContracts>;
