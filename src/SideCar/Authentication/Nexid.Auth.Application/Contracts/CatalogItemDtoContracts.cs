namespace Nexid.Auth.Contracts;

/// <summary>Requestable entitlement: an application role or a group.</summary>
public sealed record CatalogItemDtoContracts(Guid Id, string Kind, string Name, string? Description, string? ApplicationName, bool Requestable, int? MaxDurationDays, Guid? OwnerUserId, bool Privileged);
