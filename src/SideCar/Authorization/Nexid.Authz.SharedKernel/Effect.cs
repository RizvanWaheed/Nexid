namespace Nexid.Authz.SharedKernel;

/// <summary>
/// Result of one engine or policy (XACML terminology): <see cref="NotApplicable"/> means "no rule spoke about this
/// request", <see cref="Indeterminate"/> means evaluation failed (missing attribute, engine unavailable). Only the
/// decision point turns these into the final allow/deny, failing closed.
/// </summary>
public enum Effect
{
    NotApplicable = 0,
    Permit = 1,
    Deny = 2,
    Indeterminate = 3,
}
