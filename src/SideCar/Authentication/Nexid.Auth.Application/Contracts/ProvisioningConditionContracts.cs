namespace Nexid.Auth.Contracts;

public sealed record ProvisioningConditionContracts(ProvisioningFieldContracts Field, ProvisioningOperatorContracts Operator, string? Value);
