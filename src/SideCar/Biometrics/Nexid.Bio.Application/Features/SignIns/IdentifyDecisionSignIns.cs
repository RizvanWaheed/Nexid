using Nexid.Bio.Contracts;

namespace Nexid.Bio.Features.SignIns;

/// <summary>
/// Picks the user a 1:N sign-in resolves to: candidates without a user are ignored, a user's best template counts,
/// and the best user must beat the runner-up by the organisation's margin. A failure carries its reason code.
/// </summary>
public static class IdentifyDecisionSignIns
{
    public static (Guid? UserId, string? Failure) Decide(IEnumerable<IdentificationCandidateContracts> candidates, double margin)
    {
        var users = candidates.Where(c => c.UserId is not null)
            .GroupBy(c => c.UserId!.Value).Select(g => (UserId: g.Key, Score: g.Max(c => c.Score)))
            .OrderByDescending(c => c.Score).ToList();
        if (users.Count == 0) return (null, "no_user_candidate");
        if (users.Count > 1 && users[0].Score - users[1].Score < margin) return (null, "ambiguous");
        return (users[0].UserId, null);
    }
}
