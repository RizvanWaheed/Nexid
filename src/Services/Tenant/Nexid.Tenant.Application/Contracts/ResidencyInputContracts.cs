namespace Nexid.Tenant.Application.Contracts;

/// <param name="AllowedTransferHosts">Hosts (or parent domains) personal data may be sent to while transfers are restricted.</param>
public sealed record ResidencyInputContracts(bool RestrictTransfers, List<string>? AllowedTransferHosts);
