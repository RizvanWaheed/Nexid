using Nexid.Bio.Domain;

namespace Nexid.Bio.Contracts;

/// <summary>An encrypted gallery row of an active subject, as read from the database.</summary>
public sealed record GalleryRecordContracts(Guid TemplateId, Guid SubjectId, string ExternalId, Guid? UserId, BiometricPositionDomain Position, byte[] ProtectedData);
