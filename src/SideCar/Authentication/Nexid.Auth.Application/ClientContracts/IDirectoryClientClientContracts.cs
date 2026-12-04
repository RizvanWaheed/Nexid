using Nexid.Auth.SharedKernel;
using Nexid.Auth.Contracts;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Clients;

/// <summary>Port implemented by <c>DirectoryClient</c>.</summary>
[WireName("IDirectoryClient")]
public interface IDirectoryClientClientContracts
{
    Task<UserDtoContracts?> GetUserAsync(Guid userId, CancellationToken ct = default);
    Task<UserDtoContracts?> LookupAsync(string login, CancellationToken ct = default);
    Task<UserDtoContracts> CreateUserAsync(CreateUserRequestContracts request, CancellationToken ct = default, Guid? tenant = null);
    Task ConfirmEmailAsync(Guid userId, CancellationToken ct = default);
    Task<IReadOnlyList<UserBriefDtoContracts>> GetBriefsAsync(IReadOnlyCollection<Guid> ids, CancellationToken ct = default);
    Task<ClaimsDataDtoContracts?> GetClaimsDataAsync(Guid userId, Guid applicationId, CancellationToken ct = default);
    Task<IReadOnlyList<Guid>> GetExistingGroupIdsAsync(IReadOnlyCollection<Guid> groupIds, CancellationToken ct = default);
    Task<DirectorySyncResultContracts> SyncAsync(DirectorySyncBatchContracts batch, CancellationToken ct = default);
    Task<CatalogItemDtoContracts?> GetCatalogItemAsync(string kind, Guid id, CancellationToken ct = default);
    Task GrantAsync(GrantEntitlementRequestContracts request, CancellationToken ct = default);
    Task RevokeAsync(RevokeEntitlementRequestContracts request, CancellationToken ct = default);
    Task<IReadOnlyList<ReviewSourceItemContracts>> GetReviewSourceAsync(Guid? applicationId, Guid? groupId, CancellationToken ct = default);
    Task<int> CountActiveAsync(Guid tenantId, CancellationToken ct = default);
    Task<IReadOnlyList<UserReportRowContracts>> GetUserReportAsync(CancellationToken ct = default);
    Task<IReadOnlyList<EntitlementReportRowContracts>> GetEntitlementReportAsync(CancellationToken ct = default);
    Task<DirectoryViewContracts> GetDirectoryViewAsync(Guid applicationId, bool assignedOnly, CancellationToken ct = default);
}
