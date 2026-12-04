using Nexid.Authz.Contracts;
using Nexid.Authz.Rbac.Application.Contracts;
using Nexid.Authz.Rbac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rbac.Application.Features;

internal static class RbacValidationFeatures
{
    public static void Role(RoleInputContracts input)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsSlug(input.Name)) errors["name"] = ["Use 1–64 lower-case letters, digits, '-', '_' or '.', starting with a letter."];
        var bad = (input.Permissions ?? []).Where(p => !PermissionPattern.IsValid(p)).ToList();
        if (bad.Count > 0) errors["permissions"] = [$"Not of the form resourceType:action (wildcard '*' allowed): {string.Join(", ", bad)}."];
        var badParents = (input.Inherits ?? []).Where(p => !IsSlug(p)).ToList();
        if (badParents.Count > 0) errors["inherits"] = [$"Invalid role names: {string.Join(", ", badParents)}."];
        if ((input.Inherits ?? []).Contains(input.Name)) errors["inherits"] = ["A role cannot inherit itself."];
        if (input.AssignableScope is not null && ResourceScopeContracts.Normalize(input.AssignableScope) is null) errors["assignableScope"] = ["Not a scope path such as / or /org/acme."];
        if ((input.Permissions?.Count ?? 0) > 1000) errors["permissions"] = ["At most 1000 permissions per role."];
        if (errors.Count > 0) throw new DomainValidationExceptionDomain(errors.First().Value[0], errors);
    }

    public static bool IsSlug(string? s) =>
        !string.IsNullOrEmpty(s) && s.Length <= 64 && s[0] is >= 'a' and <= 'z'
        && s.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.');

    public static SubjectKey Subject(string? subject) =>
        SubjectKey.TryParse(subject, out var key) ? key : throw new DomainValidationExceptionDomain("subject must be type:id, e.g. user:7c1e… or group:finance.",
            new Dictionary<string, string[]> { ["subject"] = ["Expected type:id."] });

    public static string Scope(string? scope) =>
        scope is null ? ResourceScopeContracts.Root : ResourceScopeContracts.Normalize(scope)
            ?? throw new DomainValidationExceptionDomain("scope must be a path such as / or /org/acme/project/42.",
                new Dictionary<string, string[]> { ["scope"] = ["Invalid scope path."] });

    public static IReadOnlyList<string> Distinct(IReadOnlyList<string>? values) =>
        (values ?? []).Select(v => v.Trim()).Where(v => v.Length > 0).Distinct(StringComparer.Ordinal).ToList();
}
