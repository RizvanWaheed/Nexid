using Nexid.Authz.Expressions;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Abac.Domain;

public sealed record CompiledRule(PolicyRule Rule, CompiledExpression? Condition);

/// <summary>A policy with its target and rule conditions compiled.</summary>
public sealed class CompiledPolicy
{
    public static readonly IReadOnlyList<string> Variables = ["subject", "resource", "action", "context", "env"];

    public CompiledPolicy(Policy policy)
    {
        Policy = policy;
        Condition = string.IsNullOrWhiteSpace(policy.Condition) ? null : ExpressionCompiler.Compile(policy.Condition, Variables);
        Rules = policy.Rules.Select(r => new CompiledRule(r, string.IsNullOrWhiteSpace(r.Condition) ? null : ExpressionCompiler.Compile(r.Condition, Variables))).ToList();
        References = new HashSet<string>(
            (Condition?.References ?? Enumerable.Empty<string>()).Concat(Rules.SelectMany(r => r.Condition?.References ?? Enumerable.Empty<string>())),
            StringComparer.Ordinal);
    }

    public Policy Policy { get; }
    public CompiledExpression? Condition { get; }
    public IReadOnlyList<CompiledRule> Rules { get; }
    public IReadOnlySet<string> References { get; }

    public bool Targets(string resourceType, string action) =>
        (Policy.ResourceTypes.Count == 0 || Policy.ResourceTypes.Contains(resourceType)) && (Policy.Actions.Count == 0 || Policy.Actions.Contains(action));

    public bool Reads(string path) => References.Any(r => r == path || r.StartsWith(path + ".", StringComparison.Ordinal));

    /// <summary>
    /// Compiles every condition of <paramref name="policy"/> and returns the problems (field → message) instead of throwing.
    /// </summary>
    public static Dictionary<string, string[]> Validate(Policy policy)
    {
        var errors = new Dictionary<string, string[]>();
        if (!string.IsNullOrWhiteSpace(policy.Condition) && !ExpressionCompiler.TryCompile(policy.Condition, Variables, out _, out var e))
            errors["condition"] = [e!];
        for (var i = 0; i < policy.Rules.Count; i++)
        {
            var rule = policy.Rules[i];
            if (rule.Effect is not (Effect.Permit or Effect.Deny)) errors[$"rules[{i}].effect"] = ["Use permit or deny."];
            if (!string.IsNullOrWhiteSpace(rule.Condition) && !ExpressionCompiler.TryCompile(rule.Condition, Variables, out _, out var re))
                errors[$"rules[{i}].condition"] = [re!];
        }
        return errors;
    }
}

/// <summary>Immutable, compiled policies of a tenant (cached per revision).</summary>
public sealed class PolicySnapshot(IEnumerable<Policy> policies, CombiningAlgorithm algorithm, long revision)
{
    public IReadOnlyList<CompiledPolicy> Policies { get; } = policies.Where(p => p.Enabled)
        .OrderBy(p => p.Priority).ThenBy(p => p.Name, StringComparer.Ordinal)
        .Select(p => new CompiledPolicy(p)).ToList();

    public CombiningAlgorithm Algorithm { get; } = algorithm;
    public long Revision { get; } = revision;

    public IReadOnlyList<CompiledPolicy> Applicable(string resourceType, string action) => Policies.Where(p => p.Targets(resourceType, action)).ToList();
}

public sealed record AbacObligation(string Id, string? ArgumentsJson, bool Advice);

public sealed record PolicyOutcome(string Policy, Effect Effect, string? Rule, string? Error);

public sealed record AbacResult(Effect Effect, string Reason, IReadOnlyList<string> Matched, IReadOnlyList<AbacObligation> Obligations,
    IReadOnlyList<PolicyOutcome> Policies, IReadOnlyList<string> Trace);

/// <summary>
/// Evaluates applicable policies against the attribute variables. A rule whose condition is true yields its effect;
/// false yields NotApplicable; an evaluation error (missing attribute, wrong type) yields Indeterminate — never a silent
/// false. Rule effects combine per policy; policy effects combine with the tenant's algorithm. Obligations of the rules
/// that produced the final effect are returned.
/// </summary>
public static class AbacEvaluator
{
    public static AbacResult Evaluate(IReadOnlyList<CompiledPolicy> policies, CombiningAlgorithm algorithm,
        EvaluationContext context, bool explain = false)
    {
        var trace = explain ? new List<string>() : null;
        if (policies.Count == 0)
            return new AbacResult(Effect.NotApplicable, "No ABAC policy targets this request.", [], [], [], trace ?? []);

        var outcomes = new List<(PolicyOutcome Outcome, List<AbacObligation> Obligations)>();
        foreach (var policy in policies)
        {
            var outcome = EvaluatePolicy(policy, context, trace, out var obligations);
            outcomes.Add((outcome, obligations));
            // Short-circuit decisive outcomes (the rest cannot change the result).
            if ((algorithm is CombiningAlgorithm.DenyOverrides or CombiningAlgorithm.PermitUnlessDeny && outcome.Effect == Effect.Deny)
                || (algorithm is CombiningAlgorithm.PermitOverrides or CombiningAlgorithm.DenyUnlessPermit && outcome.Effect == Effect.Permit)
                || (algorithm == CombiningAlgorithm.FirstApplicable && outcome.Effect != Effect.NotApplicable))
                break;
        }

        var effect = Combining.Combine(algorithm, outcomes.Select(o => o.Outcome.Effect));
        var contributing = outcomes.Where(o => o.Outcome.Effect == effect).ToList();
        var reason = effect switch
        {
            Effect.Permit => $"Permitted by {string.Join(", ", contributing.Select(c => Describe(c.Outcome)))}.",
            Effect.Deny when contributing.Count > 0 => $"Denied by {string.Join(", ", contributing.Select(c => Describe(c.Outcome)))}.",
            Effect.Deny => $"Denied ({algorithm}: no policy permitted).",
            Effect.Indeterminate => $"Could not evaluate: {string.Join("; ", outcomes.Where(o => o.Outcome.Error is not null).Select(o => $"{o.Outcome.Policy}: {o.Outcome.Error}"))}.",
            _ => "No ABAC rule applies.",
        };
        trace?.Add($"policies combined with {algorithm} → {effect}");
        return new AbacResult(effect, reason,
            contributing.Select(c => c.Outcome.Rule is null ? $"policy:{c.Outcome.Policy}" : $"policy:{c.Outcome.Policy}#{c.Outcome.Rule}").ToList(),
            contributing.SelectMany(c => c.Obligations).ToList(),
            outcomes.Select(o => o.Outcome).ToList(), trace ?? []);
    }

    private static string Describe(PolicyOutcome o) => o.Rule is null ? o.Policy : $"{o.Policy} (rule {o.Rule})";

    private static PolicyOutcome EvaluatePolicy(CompiledPolicy policy, EvaluationContext context, List<string>? trace, out List<AbacObligation> obligations)
    {
        obligations = [];
        var name = policy.Policy.Name;
        if (policy.Condition is not null)
        {
            try
            {
                if (!policy.Condition.IsTrue(context))
                {
                    trace?.Add($"{name}: target condition false → not applicable");
                    return new PolicyOutcome(name, Effect.NotApplicable, null, null);
                }
            }
            catch (EvaluationException ex)
            {
                trace?.Add($"{name}: target condition error: {ex.Message} → indeterminate");
                return new PolicyOutcome(name, Effect.Indeterminate, null, ex.Message);
            }
        }

        var ruleResults = new List<(CompiledRule Rule, Effect Effect, string? Error)>();
        foreach (var rule in policy.Rules)
        {
            Effect effect;
            string? error = null;
            try
            {
                effect = rule.Condition is null || rule.Condition.IsTrue(context) ? rule.Rule.Effect : Effect.NotApplicable;
            }
            catch (EvaluationException ex)
            {
                effect = Effect.Indeterminate;
                error = ex.Message;
            }
            trace?.Add($"{name}#{rule.Rule.Id}: {(error is null ? effect == Effect.NotApplicable ? "condition false" : $"condition true → {effect}" : $"error: {error}")}");
            ruleResults.Add((rule, effect, error));
            if (policy.Policy.Algorithm == CombiningAlgorithm.FirstApplicable && effect != Effect.NotApplicable) break;
        }

        var combined = Combining.Combine(policy.Policy.Algorithm, ruleResults.Select(r => r.Effect));
        var deciding = ruleResults.FirstOrDefault(r => r.Effect == combined);
        if (combined is Effect.Permit or Effect.Deny)
            obligations = ruleResults.Where(r => r.Effect == combined)
                .SelectMany(r => r.Rule.Rule.Obligations.Select(o => new AbacObligation(o.Id, o.ArgumentsJson, o.Advice))).ToList();
        trace?.Add($"{name}: rules combined with {policy.Policy.Algorithm} → {combined}");
        return new PolicyOutcome(name, combined, deciding.Rule?.Rule.Id,
            combined == Effect.Indeterminate ? string.Join("; ", ruleResults.Where(r => r.Error is not null).Select(r => $"{r.Rule.Rule.Id}: {r.Error}")) : null);
    }
}
