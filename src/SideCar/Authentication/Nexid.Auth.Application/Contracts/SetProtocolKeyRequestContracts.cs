using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Contracts;

/// <summary>Links an application to its protocol registration (client_id, SAML entity id, WS-Fed realm, RADIUS client name…).</summary>
public sealed record SetProtocolKeyRequestContracts(AppProtocolDomain Protocol, string ProtocolKey);
