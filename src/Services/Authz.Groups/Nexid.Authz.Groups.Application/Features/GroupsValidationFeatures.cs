using Nexid.Authz.Contracts;
using Nexid.Authz.Expressions;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Groups.Application.Features;

internal static class GroupsValidationFeatures
{
    /// <summary>Names that would collide with fixed routes under /v1/groups.</summary>
    public static readonly IReadOnlySet<string> Reserved = new HashSet<string>(StringComparer.Ordinal)
        { "grants", "sync", "subjects", "check", "changes", "revision" };

    public static bool IsSlug(string? s) =>
        !string.IsNullOrEmpty(s) && !Reserved.Contains(s) && s.Length <= 128 && s[0] is >= 'a' and <= 'z'
        && s.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.');

    public static void Group(GroupInputContracts input)
    {
        if (!IsSlug(input.Name)) throw Invalid("name", "Use 1–128 lower-case letters, digits, '-', '_' or '.', starting with a letter.");
        if (input.Kind == GroupKind.Dynamic)
        {
            if (string.IsNullOrWhiteSpace(input.Rule)) throw Invalid("rule", "A dynamic group needs a rule.");
            if (!ExpressionCompiler.TryCompile(input.Rule, GroupGraph.RuleVariables, out _, out var error)) throw Invalid("rule", error!);
        }
        else if (!string.IsNullOrWhiteSpace(input.Rule))
        {
            throw Invalid("rule", "Only dynamic groups have a rule.");
        }
    }

    public static SubjectKey Member(string? member) =>
        SubjectKey.TryParse(member, out var key) ? key : throw Invalid("member", "Expected type:id, e.g. user:7c1e… or group:sales.");

    public static string Scope(string? scope) =>
        scope is null ? ResourceScopeContracts.Root : ResourceScopeContracts.Normalize(scope) ?? throw Invalid("scope", "Not a scope path such as / or /org/acme.");

    public static void Grant(GrantInputContracts input)
    {
        var p = input.Permission;
        var colon = p?.IndexOf(':') ?? -1;
        if (p is null || colon <= 0 || colon == p.Length - 1
            || !(p[..colon] == "*" || Identifiers.IsType(p[..colon])) || !(p[(colon + 1)..] == "*" || Identifiers.IsAction(p[(colon + 1)..])))
            throw Invalid("permission", "Expected resourceType:action with optional '*'.");
        if (input.Effect is not (Effect.Permit or Effect.Deny)) throw Invalid("effect", "Use permit or deny.");
    }

    public static void Writable(Domain.Group group)
    {
        if (group.Source != GroupSource.Local)
            throw new ConflictExceptionDomain($"group:{group.Name} is managed by {group.Source}; change it there or through /v1/groups/sync.", "group_synced");
    }

    public static DomainValidationExceptionDomain Invalid(string field, string message) =>
        new(message, new Dictionary<string, string[]> { [field] = [message] });
}
