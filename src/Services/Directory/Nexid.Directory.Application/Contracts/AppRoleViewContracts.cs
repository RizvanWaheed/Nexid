namespace Nexid.Directory.Application.Contracts;

public sealed record AppRoleViewContracts(Guid Id, string Name, string? Description, bool Requestable, int? MaxDurationDays, bool Privileged);
