using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>POST <c>/api/admin/users/{id:guid}/reset-mfa</c>: Reset MFA.</summary>
public sealed record ResetMfaCommandUsers(Guid Id) : ICommandCqrs<OutcomeCqrs>;
