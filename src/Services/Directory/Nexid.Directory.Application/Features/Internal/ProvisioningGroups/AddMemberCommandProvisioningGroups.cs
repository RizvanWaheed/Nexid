using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/members</c>: Add member to group.</summary>
public sealed record AddMemberCommandProvisioningGroups(Guid Id, GroupMembersChangeContracts C) : ICommandCqrs<ProvisionedGroupContracts>;
