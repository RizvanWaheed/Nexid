namespace Nexid.Directory.Application.Contracts;

public sealed record GroupInputContracts(string Name, string? Description, bool Requestable, Guid? OwnerUserId);
