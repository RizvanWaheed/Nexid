using Nexid.Auth.SharedKernel;

namespace Nexid.Privacy.Application.Contracts;

public sealed record DsarSubjectViewContracts(Guid Id, string UserName, string DisplayName, UserStatusDomain Status, bool Pseudonymized);
