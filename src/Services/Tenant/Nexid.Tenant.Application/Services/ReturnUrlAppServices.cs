using Nexid.Auth.SharedKernel;

namespace Nexid.Tenant.Application.Services;

/// <summary>The application a pending sign-in belongs to: an OIDC client_id, or an app id carried by SAML/WS-Fed resume URLs.</summary>
public sealed record ReturnUrlAppServices(AppProtocolDomain? Protocol, string? ProtocolKey, Guid? ApplicationId);
