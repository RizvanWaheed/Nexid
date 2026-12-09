using Nexid.Bio.Subjects.Domain;
using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Contracts;

/// <summary>A biometric subject as returned by every surface.</summary>
[WireName("Subject")]
public sealed record SubjectViewContracts(Guid Id, string ExternalId, string? DisplayName, Guid? UserId, string Status, DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt)
{
    public static SubjectViewContracts Of(BiometricSubject s) => new(s.Id, s.ExternalId, s.DisplayName, s.UserId, s.Status.ToString(), s.CreatedAt, s.UpdatedAt);
}
