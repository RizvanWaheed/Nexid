using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record GroupListItemContracts(Guid Id, string Name, string? Description, IdentitySourceDomain Source, bool Requestable, Guid? OwnerUserId, int Members, DateTimeOffset CreatedAt);
