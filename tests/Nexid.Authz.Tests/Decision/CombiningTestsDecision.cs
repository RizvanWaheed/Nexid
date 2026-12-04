using Nexid.Authz.SharedKernel;

namespace Nexid.Authz.Tests.Decision;

public sealed class CombiningTestsDecision
{
    private const Effect P = Effect.Permit, D = Effect.Deny, N = Effect.NotApplicable, I = Effect.Indeterminate;

    [Theory]
    [InlineData(CombiningAlgorithm.DenyOverrides, new[] { P, D }, D)]
    [InlineData(CombiningAlgorithm.DenyOverrides, new[] { P, I }, I)]
    [InlineData(CombiningAlgorithm.DenyOverrides, new[] { P, N }, P)]
    [InlineData(CombiningAlgorithm.DenyOverrides, new[] { N, N }, N)]
    [InlineData(CombiningAlgorithm.PermitOverrides, new[] { D, P }, P)]
    [InlineData(CombiningAlgorithm.PermitOverrides, new[] { D, I }, I)]
    [InlineData(CombiningAlgorithm.PermitOverrides, new[] { D, N }, D)]
    [InlineData(CombiningAlgorithm.FirstApplicable, new[] { N, D, P }, D)]
    [InlineData(CombiningAlgorithm.FirstApplicable, new[] { N, N }, N)]
    [InlineData(CombiningAlgorithm.Unanimous, new[] { P, P }, P)]
    [InlineData(CombiningAlgorithm.Unanimous, new[] { P, N }, D)]
    [InlineData(CombiningAlgorithm.DenyUnlessPermit, new[] { N, I }, D)]
    [InlineData(CombiningAlgorithm.DenyUnlessPermit, new[] { I, P }, P)]
    [InlineData(CombiningAlgorithm.PermitUnlessDeny, new[] { N, I }, P)]
    [InlineData(CombiningAlgorithm.PermitUnlessDeny, new[] { P, D }, D)]
    public void Combines(CombiningAlgorithm algorithm, Effect[] effects, Effect expected) =>
        Assert.Equal(expected, Combining.Combine(algorithm, effects));

    [Fact]
    public void Stops_at_the_first_decisive_effect()
    {
        var seen = 0;
        IEnumerable<Effect> Effects()
        {
            seen++; yield return Effect.Deny;
            seen++; yield return Effect.Permit;
        }
        Assert.Equal(Effect.Deny, Combining.Combine(CombiningAlgorithm.DenyOverrides, Effects()));
        Assert.Equal(1, seen);
    }
}
