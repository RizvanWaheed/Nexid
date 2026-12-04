using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using static Nexid.Tenant.Application.Features.Admin.AdminTenantSupportAdmin;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateBrandingCommandTenantSettings"/> (PUT <c>/api/admin/tenant/branding</c>: Update branding).</summary>
public sealed class UpdateBrandingCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateBrandingCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdateBrandingCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.branding_updated", t =>
        {
            foreach (var color in new[] { input.PrimaryColor, input.AccentColor, input.BackgroundColor, input.SurfaceColor, input.TextColor })
                if (color is null || !HexColor().IsMatch(color)) throw new DomainValidationExceptionDomain($"'{color}' is not a #RRGGBB colour.");
            foreach (var url in new[] { input.LogoUrl, input.FaviconUrl, input.PrivacyPolicyUrl, input.TermsUrl })
                if (url is { Length: > 0 } && (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps))
                    throw new DomainValidationExceptionDomain($"'{url}' must be an absolute HTTPS URL.");
            t.Branding = input;
        }, ct);
    }
}
