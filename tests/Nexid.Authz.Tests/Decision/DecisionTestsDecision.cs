using System.Text.Json;
using Nexid.Authz.Contracts;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Evaluation;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Tests.Decision;

public sealed class DecisionTestsDecision
{
    private static EngineBinding B(string name, string type, string action, params string[] engines) =>
        new() { Name = name, ResourceType = type, Action = action, Engines = [.. engines] };

    private static readonly EngineBinding[] Bindings =
    [
        B("documents", "document", "*", "rebac"),
        B("document_delete", "document", "delete", "rbac", "rebac"),
        B("approvals", "*", "approve", "abac"),
    ];

    [Theory]
    [InlineData("document", "read", "documents")]
    [InlineData("document", "delete", "document_delete")]
    [InlineData("invoice", "approve", "approvals")]
    [InlineData("document", "approve", "documents")]   // type beats action
    [InlineData("invoice", "read", "default")]
    public void The_most_specific_binding_wins(string type, string action, string expected) =>
        Assert.Equal(expected, BindingResolver.Resolve(Bindings, DecisionSettings.Defaults(), type, action).Name);

    [Fact]
    public void The_default_uses_every_engine_with_deny_overrides()
    {
        var r = BindingResolver.Resolve([], DecisionSettings.Defaults(), "anything", "read");
        Assert.Equal(new[] { "abac", "rbac", "groups", "rebac" }, r.Engines);
        Assert.Equal(CombiningAlgorithm.DenyOverrides, r.Algorithm);
    }

    [Theory]
    [InlineData(Effect.Permit, true)]
    [InlineData(Effect.Deny, false)]
    [InlineData(Effect.NotApplicable, false)]
    [InlineData(Effect.Indeterminate, false)]
    public void Only_permit_allows(Effect effect, bool allowed)
    {
        var outcome = new DecisionOutcomeServices(effect == Effect.Permit, effect, new ResolvedBinding("default", ["rbac"], CombiningAlgorithm.DenyOverrides),
            [new EngineDecisionContracts("rbac", effect)], null, 1, false, 1);
        Assert.Equal(allowed, EvaluationsEvaluation.Respond(outcome).Decision);
    }

    [Fact]
    public void Obligations_come_from_engines_that_agree_with_the_decision()
    {
        var outcome = new DecisionOutcomeServices(true, Effect.Permit, new ResolvedBinding("default", ["abac", "rbac"], CombiningAlgorithm.PermitOverrides),
        [
            new EngineDecisionContracts("abac", Effect.Permit, Obligations: [new ObligationContracts("watermark")]),
            new EngineDecisionContracts("rbac", Effect.Deny, Obligations: [new ObligationContracts("notify_owner")]),
        ], null, 1, false, 1);
        Assert.Equal(new[] { "watermark" }, outcome.Obligations.Select(o => o.Id));
    }

    [Fact]
    public void Batch_entries_override_defaults_and_merge_context()
    {
        var defaults = new EvaluationsRequestContracts(
            new AccessSubjectContracts("user", "alice"), new AccessActionContracts("read"), null,
            new Dictionary<string, JsonElement> { ["ip"] = JsonSerializer.SerializeToElement("10.0.0.1"), ["mfa"] = JsonSerializer.SerializeToElement(false) },
            null);
        var merged = EvaluationsEvaluation.Merge(defaults, new EvaluationRequestContracts(null, null, new AccessResourceContracts("document", "q3"),
            new Dictionary<string, JsonElement> { ["mfa"] = JsonSerializer.SerializeToElement(true) }));
        Assert.Equal("alice", merged.Subject!.Id);
        Assert.Equal("q3", merged.Resource!.Id);
        Assert.Equal("10.0.0.1", merged.Context!["ip"].GetString());
        Assert.True(merged.Context["mfa"].GetBoolean());
    }

    [Fact]
    public void Requests_without_a_resource_are_rejected() =>
        Assert.Throws<DomainValidationExceptionDomain>(() => EvaluationsEvaluation.ToEngineRequest(new EvaluationRequestContracts(new AccessSubjectContracts("user", "a"), new AccessActionContracts("read"), null)));
}
