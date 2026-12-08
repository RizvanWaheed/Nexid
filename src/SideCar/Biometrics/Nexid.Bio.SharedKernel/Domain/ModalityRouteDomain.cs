using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>
/// Where a modality lives: route slug (<c>/v1/biometrics/{slug}</c>), service and module name (<c>bio-{slug}</c>,
/// also its Aspire resource, Compose profile and container), database schema (<c>bio_{key}</c>) and the RFC 8176
/// <c>amr</c> values a sign-in with it carries (always <c>bio</c>, plus the registered value where one exists).
/// </summary>
[WireName("ModalityRoute")]
public sealed record ModalityRouteDomain(BiometricModalityDomain Modality, string Slug, string ServiceName, string Schema, IReadOnlyList<string> Amr)
{
    /// <summary>Factor method name projected by the Session service, e.g. <c>biometric:face</c>.</summary>
    public string FactorMethod => ModalityRoutesDomain.FactorPrefix + Slug;
}
