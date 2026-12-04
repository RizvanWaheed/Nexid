using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Contracts;

public sealed record GroupDetailViewContracts(Guid Id, string Name, string? Description, IdentitySourceDomain Source, string? ExternalId, bool Requestable, Guid? OwnerUserId,
    IReadOnlyList<GroupMemberViewContracts> Members, IReadOnlyList<GroupRoleViewContracts> Roles);
