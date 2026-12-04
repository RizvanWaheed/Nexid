namespace Nexid.Authz.SharedKernel;

/// <summary>How several effects (rules of a policy, policies of a set, engines of a binding) combine into one.</summary>
public enum CombiningAlgorithm
{
    /// <summary>Any Deny wins; else any Indeterminate → Indeterminate; else any Permit → Permit; else NotApplicable.</summary>
    DenyOverrides = 0,
    /// <summary>Any Permit wins; else any Indeterminate → Indeterminate; else any Deny → Deny; else NotApplicable.</summary>
    PermitOverrides = 1,
    /// <summary>The first effect that is not NotApplicable, in order.</summary>
    FirstApplicable = 2,
    /// <summary>Permit only if at least one Permit and no other effect (every participant must agree); else Deny.</summary>
    Unanimous = 3,
    /// <summary>Permit if any Permit, otherwise Deny (never NotApplicable or Indeterminate).</summary>
    DenyUnlessPermit = 4,
    /// <summary>Deny if any Deny, otherwise Permit.</summary>
    PermitUnlessDeny = 5,
}

public static class Combining
{
    /// <summary>Combines effects lazily: stops at the first decisive effect when the algorithm allows it.</summary>
    public static Effect Combine(CombiningAlgorithm algorithm, IEnumerable<Effect> effects)
    {
        bool permit = false, deny = false, indeterminate = false, any = false;
        foreach (var e in effects)
        {
            any = true;
            switch (algorithm)
            {
                case CombiningAlgorithm.DenyOverrides when e == Effect.Deny:
                case CombiningAlgorithm.PermitUnlessDeny when e == Effect.Deny:
                    return Effect.Deny;
                case CombiningAlgorithm.PermitOverrides when e == Effect.Permit:
                case CombiningAlgorithm.DenyUnlessPermit when e == Effect.Permit:
                    return Effect.Permit;
                case CombiningAlgorithm.FirstApplicable when e != Effect.NotApplicable:
                    return e;
                case CombiningAlgorithm.Unanimous when e != Effect.Permit:
                    return Effect.Deny;
            }
            permit |= e == Effect.Permit;
            deny |= e == Effect.Deny;
            indeterminate |= e == Effect.Indeterminate;
        }

        return algorithm switch
        {
            CombiningAlgorithm.DenyOverrides => indeterminate ? Effect.Indeterminate : permit ? Effect.Permit : Effect.NotApplicable,
            CombiningAlgorithm.PermitOverrides => indeterminate ? Effect.Indeterminate : deny ? Effect.Deny : Effect.NotApplicable,
            CombiningAlgorithm.FirstApplicable => Effect.NotApplicable,
            CombiningAlgorithm.Unanimous => any && permit ? Effect.Permit : Effect.Deny,
            CombiningAlgorithm.DenyUnlessPermit => Effect.Deny,
            CombiningAlgorithm.PermitUnlessDeny => Effect.Permit,
            _ => throw new ArgumentOutOfRangeException(nameof(algorithm), algorithm, null),
        };
    }
}
