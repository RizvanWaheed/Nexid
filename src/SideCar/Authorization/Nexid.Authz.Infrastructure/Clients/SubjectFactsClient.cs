using System.Net.Http.Json;
using System.Text.Json;
using Nexid.Authz.Contracts;
using Nexid.Authz.SharedKernel;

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

/// <summary><see cref="ISubjectFactsClientContracts"/> over the two services above.</summary>
public sealed class SubjectFactsClient(GroupsFactsClient groups, RolesFactsClient roles) : ISubjectFactsClientContracts
{
    public Task<IReadOnlyList<string>> GroupsOfAsync(SubjectKey subject, Dictionary<string, JsonElement>? attributes, CancellationToken ct) =>
        groups.GroupsOfAsync(subject, attributes, ct);

    public Task<IReadOnlyList<string>> RolesOfAsync(SubjectKey subject, IReadOnlyList<string> groupNames, string? scope, CancellationToken ct) =>
        roles.RolesOfAsync(subject, groupNames, scope, ct);
}
