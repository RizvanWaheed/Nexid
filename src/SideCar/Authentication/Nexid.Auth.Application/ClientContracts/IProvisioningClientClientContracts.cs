using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>ProvisioningClient</c>: the Directory's inbound-provisioning API.</summary>
[WireName("IProvisioningClient")]
public interface IProvisioningClientClientContracts
{
    Task<ProvisionedUserPageContracts> QueryUsersAsync(ProvisioningQueryContracts query, CancellationToken ct = default);
    Task<ProvisionedUserContracts?> GetUserAsync(Guid id, CancellationToken ct = default);
    Task<ProvisionedUserContracts> CreateUserAsync(ProvisionUserRequestContracts request, CancellationToken ct = default);
    Task<ProvisionedUserContracts> ReplaceUserAsync(Guid id, ProvisionUserRequestContracts request, CancellationToken ct = default);
    Task DeleteUserAsync(Guid id, CancellationToken ct = default);
    Task<ProvisionedGroupPageContracts> QueryGroupsAsync(ProvisioningQueryContracts query, CancellationToken ct = default);
    Task<ProvisionedGroupContracts?> GetGroupAsync(Guid id, CancellationToken ct = default);
    Task<ProvisionedGroupContracts> CreateGroupAsync(ProvisionGroupRequestContracts request, CancellationToken ct = default);
    Task<ProvisionedGroupContracts> ReplaceGroupAsync(Guid id, ProvisionGroupRequestContracts request, CancellationToken ct = default);
    Task<ProvisionedGroupContracts> ChangeMembersAsync(Guid id, GroupMembersChangeContracts change, CancellationToken ct = default);
    Task DeleteGroupAsync(Guid id, CancellationToken ct = default);
}
