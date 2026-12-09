using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

[WireName("EnrollmentResult")]
public sealed record EnrollmentResultContracts(Guid TemplateId, BiometricModalityDomain Modality, BiometricPositionDomain Position, string Algorithm, double Quality, double? Liveness, IReadOnlyList<Guid> ReplacedTemplateIds);
