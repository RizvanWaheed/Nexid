using Nexid.Auth.Password.Application.Services;
using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>Handles <see cref="ValidateCommandPasswords"/> (POST <c>/internal/passwords/validate</c>: Validate).</summary>
public sealed class ValidateCommandHandlerPasswords(ITenantContextTenancy tc, PasswordPolicyValidatorServices validator) : ICommandHandlerCqrs<ValidateCommandPasswords, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ValidateCommandPasswords command, CancellationToken ct)
    {
        var req = command.Req;
        var policy = req.Policy ?? tc.Require().PasswordPolicy;
        await validator.ValidateAsync(req.Password, policy, req.UserName, req.Email, ct);
        return OutcomeCqrs.NoContent();
    }
}
