using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Contracts;

/// <summary>Body of POST subjects. <c>userId</c> (admin only) links the subject to a Nexid user for biometric sign-in.</summary>
[WireName("CreateSubjectRequest")]
public sealed record CreateSubjectInputContracts(string ExternalId, string? DisplayName, Guid? UserId = null);
