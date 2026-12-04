using Nexid.Auth.Auditing;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Public;

/// <summary>Password first factor, self-registration and recovery (hosted login).</summary>
public static class PasswordAuthSupportPublic
{
    public static OutcomeCqrs InvalidCredentials() =>
        OutcomeCqrs.Problem(401, "invalid_credentials", "The user name or password is incorrect.");

    public static Task Failed(IAuditPublisherAuditing audit, UserDtoContracts? user, string login, string reason, CancellationToken ct) =>
        audit.RecordAsync(new AuditEntryAuditing("user.login.failed", AuditOutcomeDomain.Failure)
        {
            ActorType = "anonymous", TargetType = "user", TargetId = user?.Id.ToString(), Data = new { username = login, method = "password", reason },
        }, ct);
}
