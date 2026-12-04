using Nexid.Auth.SharedKernel;

namespace Nexid.Governance.Application.Contracts;

public sealed record CreatedRequestResponseContracts(Guid Id, AccessRequestStatusDomain Status);
