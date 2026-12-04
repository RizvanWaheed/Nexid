using Nexid.Auth.Password.Application.Contracts;
using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Password.Application.Features.Account.Passwords;

/// <summary>Handles <see cref="GetStatusQueryPasswords"/> (GET <c>/api/account/password</c>: Get password status).</summary>
public sealed class GetStatusQueryHandlerPasswords(ICurrentUserSecurity user, IDirectoryClientClientContracts directory, PasswordService passwords) : IQueryHandlerCqrs<GetStatusQueryPasswords, PasswordStatusResponseContracts>
{
    public async Task<PasswordStatusResponseContracts> HandleAsync(GetStatusQueryPasswords query, CancellationToken ct)
    {
        var profile = await directory.GetUserAsync(user.UserId, ct) ?? throw new NotFoundExceptionDomain("User");
        return new PasswordStatusResponseContracts(await passwords.ExistsAsync(user.UserId, ct), profile.Source == IdentitySourceDomain.Ldap);
    }
}
