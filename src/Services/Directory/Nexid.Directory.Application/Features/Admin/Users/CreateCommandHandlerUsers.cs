using Nexid.Auth.Clients;
using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;
using Nexid.Directory.Application.Services;
using Nexid.Auth.SharedKernel;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>Handles <see cref="CreateCommandUsers"/> (POST <c>/api/admin/users</c>: Create user).</summary>
public sealed class CreateCommandHandlerUsers(UserService users, IPasswordClientClientContracts passwords) : ICommandHandlerCqrs<CreateCommandUsers, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateCommandUsers command, CancellationToken ct)
    {
        var input = command.Input;
        var user = await users.CreateAsync(new CreateUserRequestContracts(input.Email, null, input.DisplayName, input.GivenName, input.FamilyName, input.Department,
            input.JobTitle, EmailConfirmed: true, AdminRole: input.AdminRole), ct);

        string? passwordError = null;
        try
        {
            if (!string.IsNullOrEmpty(input.Password)) await passwords.SetPasswordAsync(user.Id, input.Password, ct);
            if (input.SendInvitation || string.IsNullOrEmpty(input.Password)) await passwords.SendInvitationAsync(user.Id, ct);
        }
        catch (RemoteServiceExceptionDomain ex)
        {
            passwordError = ex.Message; // the identity exists; the admin can retry the invitation
        }
        return OutcomeCqrs.Created($"/api/admin/users/{user.Id}", new CreatedUserResponseContracts(user.Id, passwordError));
    }
}
