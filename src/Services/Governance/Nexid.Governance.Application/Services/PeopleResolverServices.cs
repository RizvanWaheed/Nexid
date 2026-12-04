using Nexid.Auth.Clients;
using Nexid.Auth.SharedKernel;
using Nexid.Governance.Application.Contracts;

namespace Nexid.Governance.Application.Services;

/// <summary>Batch-resolves user ids to display data from the Directory (one call per list).</summary>
public static class PeopleResolverServices
{
    public static async Task<Func<Guid, PersonViewContracts>> ResolveAsync(this IDirectoryClientClientContracts directory, IEnumerable<Guid> ids, CancellationToken ct)
    {
        var briefs = (await directory.GetBriefsAsync(ids.Distinct().ToList(), ct)).ToDictionary(b => b.Id);
        return id => briefs.TryGetValue(id, out var b)
            ? new PersonViewContracts(b.Id, b.UserName, b.DisplayName, b.Department, b.Status, b.LastLoginAt)
            : new PersonViewContracts(id, "unknown", "Unknown user", null, UserStatusDomain.Deprovisioned, null);
    }
}
