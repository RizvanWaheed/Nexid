using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

[WireName("IdentificationCandidate")]
public sealed record IdentificationCandidateContracts(Guid SubjectId, string ExternalId, Guid? UserId, double Score, BiometricPositionDomain Position);
