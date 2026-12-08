using Nexid.Auth;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Tests.Domain;

/// <summary>Positions per modality, template retention and the route table every service and the gateway rely on.</summary>
public sealed class ModalityRulesTestsDomain
{
    [Theory]
    [InlineData(BiometricModalityDomain.Fingerprint, BiometricPositionDomain.RightIndex, true)]
    [InlineData(BiometricModalityDomain.Fingerprint, BiometricPositionDomain.LeftEye, false)]
    [InlineData(BiometricModalityDomain.Iris, BiometricPositionDomain.LeftEye, true)]
    [InlineData(BiometricModalityDomain.Face, BiometricPositionDomain.Unspecified, true)]
    [InlineData(BiometricModalityDomain.Face, BiometricPositionDomain.RightHand, false)]
    [InlineData(BiometricModalityDomain.PalmVein, BiometricPositionDomain.LeftHand, true)]
    public void Position_rules(BiometricModalityDomain modality, BiometricPositionDomain position, bool allowed) =>
        Assert.Equal(allowed, ModalityRulesDomain.IsPositionAllowed(modality, position));

    [Fact]
    public void Retention_evicts_the_oldest_beyond_the_limit_for_the_same_position()
    {
        var now = DateTimeOffset.UtcNow;
        var subjectId = Guid.NewGuid();
        BiometricTemplate Make(int minutes, BiometricPositionDomain position = BiometricPositionDomain.RightIndex) =>
            BiometricTemplate.Create(subjectId, BiometricModalityDomain.Fingerprint, position, CaptureSourceDomain.Scanner, "sourceafis-3", [1, 2, 3], "k1", 70, now.AddMinutes(minutes));
        var oldest = Make(0);
        var existing = new[] { Make(2), oldest, Make(1), Make(0, BiometricPositionDomain.LeftIndex) };
        var evicted = TemplateRetention.SelectEvictions(existing, BiometricPositionDomain.RightIndex, maxTemplatesPerPosition: 2);
        Assert.Equal(2, evicted.Count);
        Assert.Equal(oldest.Id, evicted[0].Id);
        Assert.All(evicted, t => Assert.Equal(BiometricPositionDomain.RightIndex, t.Position));
    }

    [Fact]
    public void Every_modality_has_one_route_service_and_schema()
    {
        Assert.Equal(Enum.GetValues<BiometricModalityDomain>().Length, ModalityRoutesDomain.All.Count);
        Assert.Equal(ServiceNames.BioModalities.Order(), ModalityRoutesDomain.All.Select(r => r.ServiceName).Order());
        Assert.All(ModalityRoutesDomain.All, r =>
        {
            Assert.Equal($"bio-{r.Slug}", r.ServiceName);
            Assert.Equal("bio_" + r.Slug.Replace("-", "", StringComparison.Ordinal), r.Schema);
            Assert.Contains(ModalityRoutesDomain.BiometricAmr, r.Amr);
            Assert.Same(r, ModalityRoutesDomain.FindBySlug(r.Slug));
            Assert.Same(r, ModalityRoutesDomain.For(r.Modality));
        });
        Assert.Equal(ServiceNames.BioSubjects, ModalityRoutesDomain.SubjectsService);
    }
}
