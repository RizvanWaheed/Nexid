using Nexid.Auth.Password.Application.Services;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>Handles <see cref="HasPasswordQueryPasswords"/> (GET <c>/internal/passwords/{userId:guid}/exists</c>: Does the user have a password).</summary>
public sealed class HasPasswordQueryHandlerPasswords(PasswordService passwords) : IQueryHandlerCqrs<HasPasswordQueryPasswords, BoolDtoContracts>
{
    public async Task<BoolDtoContracts> HandleAsync(HasPasswordQueryPasswords query, CancellationToken ct)
    {
        var userId = query.UserId;
        return new BoolDtoContracts(await passwords.ExistsAsync(userId, ct));
    }
}
