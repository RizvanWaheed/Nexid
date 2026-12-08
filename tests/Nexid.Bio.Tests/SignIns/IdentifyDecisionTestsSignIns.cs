using Nexid.Bio.Contracts;
using Nexid.Bio.Domain;
using Nexid.Bio.Features.SignIns;

namespace Nexid.Bio.Tests.SignIns;

/// <summary>1:N sign-in resolves to one user only when that user clearly beats every other user.</summary>
public sealed class IdentifyDecisionTestsSignIns
{
    private static IdentificationCandidateContracts Candidate(Guid? user, double score) =>
        new(Guid.NewGuid(), "ext", user, score, BiometricPositionDomain.Unspecified);

    [Fact]
    public void The_best_user_wins_when_clear_of_the_runner_up()
    {
        var alice = Guid.NewGuid();
        var (user, failure) = IdentifyDecisionSignIns.Decide([Candidate(alice, 0.92), Candidate(Guid.NewGuid(), 0.80)], 0.05);
        Assert.Equal(alice, user);
        Assert.Null(failure);
    }

    [Fact]
    public void Two_users_within_the_margin_are_ambiguous()
    {
        var (user, failure) = IdentifyDecisionSignIns.Decide([Candidate(Guid.NewGuid(), 0.92), Candidate(Guid.NewGuid(), 0.90)], 0.05);
        Assert.Null(user);
        Assert.Equal("ambiguous", failure);
    }

    [Fact]
    public void Several_templates_of_the_same_user_do_not_compete()
    {
        var alice = Guid.NewGuid();
        var (user, _) = IdentifyDecisionSignIns.Decide([Candidate(alice, 0.92), Candidate(alice, 0.91), Candidate(Guid.NewGuid(), 0.70)], 0.05);
        Assert.Equal(alice, user);
    }

    [Fact]
    public void Subjects_without_a_user_are_ignored()
    {
        var alice = Guid.NewGuid();
        var (user, _) = IdentifyDecisionSignIns.Decide([Candidate(null, 0.99), Candidate(alice, 0.85)], 0.05);
        Assert.Equal(alice, user);

        var (none, failure) = IdentifyDecisionSignIns.Decide([Candidate(null, 0.99)], 0.05);
        Assert.Null(none);
        Assert.Equal("no_user_candidate", failure);
    }

    [Fact]
    public void A_single_user_needs_no_margin()
    {
        var alice = Guid.NewGuid();
        Assert.Equal(alice, IdentifyDecisionSignIns.Decide([Candidate(alice, 0.70)], 0.5).UserId);
    }
}
