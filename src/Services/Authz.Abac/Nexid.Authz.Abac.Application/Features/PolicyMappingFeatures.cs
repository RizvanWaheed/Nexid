using System.Text.Json;
using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features;

internal static class PolicyMappingFeatures
{
    public static bool IsSlug(string? s) =>
        !string.IsNullOrEmpty(s) && s is not ("validate" or "test") && s.Length <= 128 && s[0] is >= 'a' and <= 'z'
        && s.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '-' or '_' or '.');

    /// <summary>Validates shape and compiles every condition; all problems are reported together.</summary>
    public static Policy ToPolicy(PolicyInputContracts input, Policy? into = null)
    {
        var errors = new Dictionary<string, string[]>();
        if (!IsSlug(input.Name)) errors["name"] = ["Use 1–128 lower-case letters, digits, '-', '_' or '.', starting with a letter."];
        if (input.Rules is null || input.Rules.Count == 0) errors["rules"] = ["A policy needs at least one rule."];
        else if (input.Rules.Count > 200) errors["rules"] = ["At most 200 rules per policy."];
        if (input.Rules?.GroupBy(r => r.Id).Any(g => g.Count() > 1) == true) errors["rules"] = ["Rule ids must be unique within the policy."];
        foreach (var (rule, i) in (input.Rules ?? []).Select((r, i) => (r, i)))
        {
            if (!IsSlug(rule.Id)) errors[$"rules[{i}].id"] = ["Rule ids are slugs."];
            foreach (var o in rule.Obligations ?? [])
                if (!IsSlug(o.Id)) errors[$"rules[{i}].obligations"] = [$"'{o.Id}' is not a valid obligation id."];
        }
        var badTypes = (input.ResourceTypes ?? []).Where(t => !Identifiers.IsType(t)).ToList();
        if (badTypes.Count > 0) errors["resourceTypes"] = [$"Invalid resource types: {string.Join(", ", badTypes)}."];
        var badActions = (input.Actions ?? []).Where(a => !Identifiers.IsAction(a)).ToList();
        if (badActions.Count > 0) errors["actions"] = [$"Invalid actions: {string.Join(", ", badActions)}."];
        if (errors.Count > 0) throw new DomainValidationExceptionDomain(errors.First().Value[0], errors);

        var policy = into ?? new Policy { Name = input.Name };
        policy.Name = input.Name;
        policy.Description = input.Description?.Trim();
        policy.Enabled = input.Enabled;
        policy.Priority = input.Priority;
        policy.ResourceTypes = (input.ResourceTypes ?? []).Distinct(StringComparer.Ordinal).ToList();
        policy.Actions = (input.Actions ?? []).Distinct(StringComparer.Ordinal).ToList();
        policy.Condition = string.IsNullOrWhiteSpace(input.Condition) ? null : input.Condition.Trim();
        policy.Algorithm = input.Algorithm;
        policy.Rules = input.Rules!.Select(r => new PolicyRule
        {
            Id = r.Id,
            Description = r.Description?.Trim(),
            Effect = r.Effect,
            Condition = string.IsNullOrWhiteSpace(r.Condition) ? null : r.Condition.Trim(),
            Obligations = (r.Obligations ?? []).Select(o => new ObligationSpec
            {
                Id = o.Id,
                Advice = o.Advice,
                ArgumentsJson = o.Arguments is null ? null : JsonSerializer.Serialize(o.Arguments),
            }).ToList(),
        }).ToList();

        var compileErrors = CompiledPolicy.Validate(policy);
        if (compileErrors.Count > 0) throw new DomainValidationExceptionDomain(compileErrors.First().Value[0], compileErrors);
        return policy;
    }

    public static PolicyViewContracts View(Policy p) =>
        new(p.Name, p.Description, p.Enabled, p.Priority, p.ResourceTypes, p.Actions, p.Condition, p.Algorithm,
            p.Rules.Select(r => new RuleInputContracts(r.Id, r.Effect, r.Condition, r.Description,
                r.Obligations.Select(o => new ObligationInputContracts(o.Id, o.Advice, o.Arguments())).ToList())).ToList(),
            p.Version, SafeReferences(p), p.CreatedAt, p.UpdatedAt);

    private static IReadOnlyList<string> SafeReferences(Policy p)
    {
        try { return new CompiledPolicy(p).References.Order(StringComparer.Ordinal).ToList(); }
        catch (Expressions.ExpressionException) { return []; }
    }
}
