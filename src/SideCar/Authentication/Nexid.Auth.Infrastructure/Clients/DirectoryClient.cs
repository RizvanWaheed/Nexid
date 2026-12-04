using Nexid.Auth.Contracts;
using Nexid.Auth.Http;

namespace Nexid.Auth.Clients;

/// <summary>Internal API of the Directory service (identity profile, groups, entitlements).</summary>
public sealed class DirectoryClient(HttpClient http) : ServiceClientBaseHttp(http, ServiceNames.Directory), IDirectoryClientClientContracts
{
    public Task<UserDtoContracts?> GetUserAsync(Guid userId, CancellationToken ct = default) => GetAsync<UserDtoContracts>($"internal/users/{userId}", ct);

    /// <summary>Finds a user of the current tenant by user name or e-mail.</summary>
    public Task<UserDtoContracts?> LookupAsync(string login, CancellationToken ct = default) =>
        GetAsync<UserDtoContracts>($"internal/users/lookup?login={Uri.EscapeDataString(login)}", ct);

    public async Task<UserDtoContracts> CreateUserAsync(CreateUserRequestContracts request, CancellationToken ct = default, Guid? tenant = null) =>
        (await PostAsync<UserDtoContracts>("internal/users", request, ct, tenant))!;

    public Task ConfirmEmailAsync(Guid userId, CancellationToken ct = default) => PostAsync($"internal/users/{userId}/email-confirmed", null, ct);

    public async Task<IReadOnlyList<UserBriefDtoContracts>> GetBriefsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default) =>
        ids.Count == 0 ? [] : await PostAsync<List<UserBriefDtoContracts>>("internal/users/brief", new UserIdsRequestContracts(ids), ct) ?? [];

    public Task<ClaimsDataDtoContracts?> GetClaimsDataAsync(Guid userId, Guid applicationId, CancellationToken ct = default) =>
        GetAsync<ClaimsDataDtoContracts>($"internal/users/{userId}/claims-data?applicationId={applicationId}", ct);

    public async Task<IReadOnlyList<Guid>> GetExistingGroupIdsAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken ct = default) =>
        groupIds.Count == 0 ? [] : await PostAsync<List<Guid>>("internal/groups/existing", new GroupIdsRequestContracts(groupIds), ct) ?? [];

    public async Task<DirectorySyncResultContracts> SyncAsync(DirectorySyncBatchContracts batch, CancellationToken ct = default) =>
        (await PostAsync<DirectorySyncResultContracts>("internal/directory-sync", batch, ct))!;

    public Task<CatalogItemDtoContracts?> GetCatalogItemAsync(string kind, Guid id, CancellationToken ct = default) =>
        GetAsync<CatalogItemDtoContracts>($"internal/catalog/{kind}/{id}", ct);

    public Task GrantAsync(GrantEntitlementRequestContracts request, CancellationToken ct = default) => PostAsync("internal/entitlements/grant", request, ct);

    public Task RevokeAsync(RevokeEntitlementRequestContracts request, CancellationToken ct = default) => PostAsync("internal/entitlements/revoke", request, ct);

    public async Task<IReadOnlyList<ReviewSourceItemContracts>> GetReviewSourceAsync(Guid? applicationId, Guid? groupId, CancellationToken ct = default) =>
        await GetAsync<List<ReviewSourceItemContracts>>($"internal/entitlements/review-source?applicationId={applicationId}&groupId={groupId}", ct) ?? [];

    public async Task<int> CountActiveAsync(Guid tenantId, CancellationToken ct = default) =>
        (await GetAsync<CountDtoContracts>($"internal/users/count-active?tenantId={tenantId}", ct))?.Value ?? 0;

    public async Task<IReadOnlyList<UserReportRowContracts>> GetUserReportAsync(CancellationToken ct = default) =>
        await GetAsync<List<UserReportRowContracts>>("internal/reports/users", ct) ?? [];

    public async Task<IReadOnlyList<EntitlementReportRowContracts>> GetEntitlementReportAsync(CancellationToken ct = default) =>
        await GetAsync<List<EntitlementReportRowContracts>>("internal/reports/entitlements", ct) ?? [];

    public async Task<DirectoryViewContracts> GetDirectoryViewAsync(Guid applicationId, bool assignedOnly, CancellationToken ct = default) =>
        await GetAsync<DirectoryViewContracts>($"internal/directory-view?applicationId={applicationId}&assignedOnly={(assignedOnly ? "true" : "false")}", ct)
        ?? throw new InvalidOperationException("The directory view is unavailable.");
}
