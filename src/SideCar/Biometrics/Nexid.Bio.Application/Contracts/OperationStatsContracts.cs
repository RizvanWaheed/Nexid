using Nexid.Bio.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Contracts;

/// <summary>Counts for the admin console, over the requested window.</summary>
[WireName("BiometricOperationStats")]
public sealed record OperationStatsContracts(BiometricModalityDomain Modality, int Templates, int Subjects, int Enrollments, int Verifications, int Matches, int Rejections, int Identifications, DateTimeOffset Since);
