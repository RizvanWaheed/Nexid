using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Contracts;

/// <summary>Body of PATCH subjects/{id}: any of display name and status (<c>Active</c> or <c>Suspended</c>).</summary>
[WireName("UpdateSubjectRequest")]
public sealed record UpdateSubjectInputContracts(string? DisplayName, string? Status);
