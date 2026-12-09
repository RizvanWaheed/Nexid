using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Nexid.Auth;
using Nexid.Auth.SharedKernel;
using Nexid.Auth.Tenancy;
using Nexid.Common.Cqrs;
using Nexid.Common.SharedKernel;
using Nexid.Tenant.Application.Contracts;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Tenant.Application.Services;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateSignInMethodsCommandTenantSettings"/> (PUT <c>/api/admin/tenant/sign-in-methods</c>: Update the e-mail, SMS, push and passwordless sign-in methods.)</summary>
public sealed class UpdateSignInMethodsCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateSignInMethodsCommandTenantSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateSignInMethodsCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        var raw = (input.SmsCountryCodes ?? []).Where(c => !string.IsNullOrWhiteSpace(c)).ToList();
        if (raw.Any(c => c.Trim().TrimStart('+').Any(ch => !char.IsAsciiDigit(ch)) || c.Count(char.IsAsciiDigit) is 0 or > 4))
            throw new DomainValidationExceptionDomain("Country calling codes look like +92 or +1.");
        var codes = raw.Select(c => "+" + new string(c.Where(char.IsAsciiDigit).ToArray())).Distinct().ToList();
        return await m.ApplyAsync("admin.tenant.sign_in_methods_updated", t => t.SignInMethods = new SignInMethodsPolicyDomain
        {
            EmailMfa = input.EmailMfa, SmsMfa = input.SmsMfa, PushMfa = input.PushMfa, MagicLinks = input.MagicLinks, EmailCodes = input.EmailCodes,
            MagicLinkSameBrowser = input.MagicLinkSameBrowser, PushNumberMatching = input.PushNumberMatching, SmsCountryCodes = codes,
        }, ct);
    }
}
