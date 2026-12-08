using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

[WireName("TemplateSummary")]
public sealed record TemplateSummaryContracts(Guid Id, Guid SubjectId, BiometricModalityDomain Modality, BiometricPositionDomain Position, CaptureSourceDomain Source, string Algorithm, double QualityScore, DateTimeOffset CreatedAt);
