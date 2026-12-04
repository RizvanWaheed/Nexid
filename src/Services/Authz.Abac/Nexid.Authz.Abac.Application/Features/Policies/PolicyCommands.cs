using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Authz.Abac.Application.Features.Policies;

/// <summary>POST <c>/v1/abac/policies</c>: Create a policy (all conditions are compiled first).</summary>
public sealed record CreatePolicyCommandPolicies(PolicyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>PUT <c>/v1/abac/policies/{name}</c>: Replace a policy (its version increments).</summary>
public sealed record UpdatePolicyCommandPolicies(string Name, PolicyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/abac/policies/{name}</c>.</summary>
public sealed record DeletePolicyCommandPolicies(string Name) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/abac/policies/{name}</c>.</summary>
public sealed record GetPolicyQueryPolicies(string Name) : IQueryCqrs<PolicyViewContracts?>;

/// <summary>GET <c>/v1/abac/policies?resourceType=&amp;action=</c>: Policies in evaluation order.</summary>
public sealed record ListPoliciesQueryPolicies(string? ResourceType, string? Action) : IQueryCqrs<IReadOnlyList<PolicyViewContracts>>;

/// <summary>POST <c>/v1/abac/policies/validate</c>: Compile a policy without saving it.</summary>
public sealed record ValidatePolicyQueryPolicies(PolicyInputContracts Input) : IQueryCqrs<PolicyViewContracts>;

/// <summary>POST <c>/v1/abac/policies/test</c>: Evaluate a request against the saved policies, optionally with an unsaved one.</summary>
public sealed record TestPolicyQueryPolicies(TestPolicyRequestContracts Request) : IQueryCqrs<TestPolicyResponseContracts>;
