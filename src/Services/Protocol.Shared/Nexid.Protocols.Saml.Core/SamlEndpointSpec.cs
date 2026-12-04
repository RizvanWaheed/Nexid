namespace Nexid.Protocols.Saml.Core;

/// <summary>A metadata endpoint (SingleSignOnService, AssertionConsumerService, SingleLogoutService, PassiveRequestorEndpoint).</summary>
public sealed record SamlEndpointSpec(string Kind, string Binding, string Location, int? Index, bool IsDefault);
