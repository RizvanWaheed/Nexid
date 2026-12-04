using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Services;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>Handles <see cref="CreateCommandUsers"/> (POST <c>/internal/users</c>: Create user).</summary>
public sealed class CreateCommandHandlerUsers(UserService users) : ICommandHandlerCqrs<CreateCommandUsers, UserDtoContracts>
{
    public async Task<UserDtoContracts> HandleAsync(CreateCommandUsers command, CancellationToken ct)
    {
        var request = command.Request;
        return (await users.CreateAsync(request, ct)).ToDto();
    }
}
