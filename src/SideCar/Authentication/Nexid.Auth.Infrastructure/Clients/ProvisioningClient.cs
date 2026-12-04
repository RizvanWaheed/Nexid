using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

public sealed class ProvisioningClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Directory), IProvisioningClientClientContracts
{
    private const string Base = "internal/provisioning";

    public async Task<ProvisionedUserPageContracts> QueryUsersAsync(ProvisioningQueryContracts query, CancellationToken ct = default) =>
        await PostAsync<ProvisionedUserPageContracts>($"{Base}/users/query", query, ct) ?? new ProvisionedUserPageContracts(0, []);

    public Task<ProvisionedUserContracts?> GetUserAsync(Guid id, CancellationToken ct = default) => GetAsync<ProvisionedUserContracts>($"{Base}/users/{id}", ct);

    public async Task<ProvisionedUserContracts> CreateUserAsync(ProvisionUserRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<ProvisionedUserContracts>($"{Base}/users", request, ct))!;

    public async Task<ProvisionedUserContracts> ReplaceUserAsync(Guid id, ProvisionUserRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<ProvisionedUserContracts>($"{Base}/users/{id}/replace", request, ct))!;

    public Task DeleteUserAsync(Guid id, CancellationToken ct = default) => PostAsync($"{Base}/users/{id}/delete", null, ct);

    public async Task<ProvisionedGroupPageContracts> QueryGroupsAsync(ProvisioningQueryContracts query, CancellationToken ct = default) =>
        await PostAsync<ProvisionedGroupPageContracts>($"{Base}/groups/query", query, ct) ?? new ProvisionedGroupPageContracts(0, []);

    public Task<ProvisionedGroupContracts?> GetGroupAsync(Guid id, CancellationToken ct = default) => GetAsync<ProvisionedGroupContracts>($"{Base}/groups/{id}", ct);

    public async Task<ProvisionedGroupContracts> CreateGroupAsync(ProvisionGroupRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<ProvisionedGroupContracts>($"{Base}/groups", request, ct))!;

    public async Task<ProvisionedGroupContracts> ReplaceGroupAsync(Guid id, ProvisionGroupRequestContracts request, CancellationToken ct = default) =>
        (await PostAsync<ProvisionedGroupContracts>($"{Base}/groups/{id}/replace", request, ct))!;

    public async Task<ProvisionedGroupContracts> ChangeMembersAsync(Guid id, GroupMembersChangeContracts change, CancellationToken ct = default) =>
        (await PostAsync<ProvisionedGroupContracts>($"{Base}/groups/{id}/members", change, ct))!;

    public Task DeleteGroupAsync(Guid id, CancellationToken ct = default) => PostAsync($"{Base}/groups/{id}/delete", null, ct);
}
