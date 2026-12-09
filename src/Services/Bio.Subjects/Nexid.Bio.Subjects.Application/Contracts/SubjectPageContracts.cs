using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Subjects.Application.Contracts;

[WireName("SubjectPage")]
public sealed record SubjectPageContracts(IReadOnlyList<SubjectViewContracts> Items, int Total, int Skip, int Take);
