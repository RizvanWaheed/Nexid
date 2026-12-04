namespace Nexid.Directory.Application.Contracts;

public sealed record AppRoleInputContracts(string Name, string? Description, bool Requestable, int? MaxDurationDays, bool Privileged);
