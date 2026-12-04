using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Contracts;

/// <summary>
/// Facts other engines need about a subject: transitive group memberships (Groups service) and effective roles
/// (RBAC service). Implemented over HTTP in Infrastructure; engines use the facts in the request when present.
/// </summary>
public interface ISubjectFactsClientContracts
{
    Task<IReadOnlyList<string>> GroupsOfAsync(SubjectKey subject, Dictionary<string, System.Text.Json.JsonElement>? attributes, CancellationToken ct);

    Task<IReadOnlyList<string>> RolesOfAsync(SubjectKey subject, IReadOnlyList<string> groups, string? scope, CancellationToken ct);
}

/// <summary>Internal request bodies of the facts endpoints.</summary>
public sealed record GroupsOfRequestContracts(string Subject, Dictionary<string, System.Text.Json.JsonElement>? Attributes = null);

public sealed record RolesOfRequestContracts(string Subject, IReadOnlyList<string>? Groups = null, string? Scope = null);

public sealed record NamesResponseContracts(IReadOnlyList<string> Names, long Revision);
