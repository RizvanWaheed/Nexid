using System.Net.Http.Json;
using System.Text.Json;
using Nexid.Authz.Contracts;
using Nexid.Authz.SharedKernel;
using Nexid.Common.Deployment;

namespace Nexid.Authz.Clients;

/// <summary>Groups of a subject from the Groups service.</summary>
public sealed class GroupsFactsClient(HttpClient http)
{
    public async Task<IReadOnlyList<string>> GroupsOfAsync(SubjectKey subject, Dictionary<string, JsonElement>? attributes, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("internal/v1/facts/groups", new GroupsOfRequestContracts(subject.ToString(), attributes), AuthzJsonContracts.Options, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<NamesResponseContracts>(AuthzJsonContracts.Options, ct))?.Names ?? [];
    }
}

/// <summary>Effective roles of a subject from the RBAC service.</summary>
public sealed class RolesFactsClient(HttpClient http)
{
    public async Task<IReadOnlyList<string>> RolesOfAsync(SubjectKey subject, IReadOnlyList<string> groups, string? scope, CancellationToken ct)
    {
        using var response = await http.PostAsJsonAsync("internal/v1/facts/roles", new RolesOfRequestContracts(subject.ToString(), groups, scope), AuthzJsonContracts.Options, ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<NamesResponseContracts>(AuthzJsonContracts.Options, ct))?.Names ?? [];
    }
}

/// <summary>
/// <see cref="ISubjectFactsClientContracts"/> over the two services above. A model that is not deployed (Nexid:Modules)
/// contributes no facts: no groups without the Groups service, no roles without RBAC. That is an answer, not a failure,
/// so engines keep deciding on what they have instead of reporting Indeterminate.
/// </summary>
public sealed class SubjectFactsClient(GroupsFactsClient groups, RolesFactsClient roles, DeployedModulesDeployment modules) : ISubjectFactsClientContracts
{
    private static readonly IReadOnlyList<string> None = [];

    public Task<IReadOnlyList<string>> GroupsOfAsync(SubjectKey subject, Dictionary<string, JsonElement>? attributes, CancellationToken ct) =>
        modules.IsDeployed(ServiceNames.Host(ServiceNames.Groups)) ? groups.GroupsOfAsync(subject, attributes, ct) : Task.FromResult(None);

    public Task<IReadOnlyList<string>> RolesOfAsync(SubjectKey subject, IReadOnlyList<string> groupNames, string? scope, CancellationToken ct) =>
        modules.IsDeployed(ServiceNames.Host(ServiceNames.Rbac)) ? roles.RolesOfAsync(subject, groupNames, scope, ct) : Task.FromResult(None);
}
