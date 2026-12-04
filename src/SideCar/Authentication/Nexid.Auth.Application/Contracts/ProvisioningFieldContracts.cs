namespace Nexid.Auth.Contracts;

/// <summary>Attributes that inbound provisioning (SCIM) may filter on; translated to SQL by the Directory service.</summary>
public enum ProvisioningFieldContracts { Id, UserName, ExternalId, Email, DisplayName, GivenName, FamilyName, Active }
