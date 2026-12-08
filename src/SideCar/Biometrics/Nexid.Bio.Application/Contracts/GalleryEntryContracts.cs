using Nexid.Bio.Abstractions;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Contracts;

/// <summary>A decrypted, prepared gallery template held in memory for 1:N search.</summary>
public sealed record GalleryEntryContracts(Guid SubjectId, string ExternalId, Guid? UserId, Guid TemplateId, BiometricPositionDomain Position, IPreparedTemplateAbstractions Template);
