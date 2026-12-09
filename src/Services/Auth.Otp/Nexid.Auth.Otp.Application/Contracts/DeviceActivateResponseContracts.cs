namespace Nexid.Auth.Otp.Application.Contracts;

public sealed record DeviceActivateResponseContracts(Guid DeviceId, string Tenant, string UserName);
