using System.Text.Json;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Expressions;
using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Tests.Engines;

public sealed class AbacTestsEngines
{
    private static readonly DateTimeOffset Now = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static EvaluationContext Context(string json)
    {
        using var doc = JsonDocument.Parse(json);
        return new EvaluationContext((IReadOnlyDictionary<string, object?>)Values.FromJson(doc.RootElement)!, Now);
    }

    private static Policy MakePolicy(string name, params PolicyRule[] rules) =>
        new() { Name = name, ResourceTypes = ["document"], Actions = ["read"], Rules = [.. rules] };

    private static PolicyRule Rule(string id, Effect effect, string condition) => new() { Id = id, Effect = effect, Condition = condition };

    private static readonly CompiledPolicy[] Policies =
    [
        new(MakePolicy("same_department", Rule("permit_department", Effect.Permit, "subject.department == resource.department"))),
        new(MakePolicy("classified", Rule("deny_secret", Effect.Deny, "resource.classification == 'secret' && subject.clearance < 3"))),
    ];

    [Fact]
    public void Permits_when_a_rule_permits_and_none_denies() =>
        Assert.Equal(Effect.Permit, AbacEvaluator.Evaluate(Policies, CombiningAlgorithm.DenyOverrides, Context("""
            {"subject":{"department":"sales","clearance":1},"resource":{"department":"sales","classification":"internal"},"action":{"name":"read"},"context":{},"env":{}}
            """)).Effect);

    [Fact]
    public void Deny_overrides() =>
        Assert.Equal(Effect.Deny, AbacEvaluator.Evaluate(Policies, CombiningAlgorithm.DenyOverrides, Context("""
            {"subject":{"department":"sales","clearance":1},"resource":{"department":"sales","classification":"secret"},"action":{"name":"read"},"context":{},"env":{}}
            """)).Effect);

    [Fact]
    public void A_missing_attribute_is_indeterminate_never_a_silent_permit() =>
        Assert.Equal(Effect.Indeterminate, AbacEvaluator.Evaluate(Policies, CombiningAlgorithm.DenyOverrides, Context("""
            {"subject":{"department":"sales"},"resource":{"department":"sales","classification":"secret"},"action":{"name":"read"},"context":{},"env":{}}
            """)).Effect);

    [Fact]
    public void Policies_target_types_and_actions()
    {
        Assert.True(Policies[0].Targets("document", "read"));
        Assert.False(Policies[0].Targets("document", "write"));
    }
}
