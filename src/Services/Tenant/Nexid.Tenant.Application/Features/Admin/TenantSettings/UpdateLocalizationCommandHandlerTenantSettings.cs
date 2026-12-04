using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateLocalizationCommandTenantSettings"/> (PUT <c>/api/admin/tenant/localization</c>: Update the languages offered and the default language).</summary>
/// <remarks>
/// Codes are normalised to the shipped BCP 47 form (<c>pt_BR</c> → <c>pt-BR</c>, <c>zh-CN</c> → <c>zh-Hans</c>) and must be shipped
/// languages. When a list is given it must contain the default. An empty list offers every shipped language.
/// </remarks>
public sealed class UpdateLocalizationCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateLocalizationCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdateLocalizationCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.localization_updated", t => t.Localization = Validate(input), ct);
    }

    internal static LocalizationPolicyDomain Validate(LocalizationPolicyDomain input)
    {
        var defaultLocale = LocalesDomain.Normalize(input.DefaultLocale)
            ?? throw new DomainValidationExceptionDomain($"Unknown default language '{input.DefaultLocale}'. Supported: {string.Join(", ", LocalesDomain.Codes)}.");
        var supported = new List<string>();
        foreach (var requested in input.SupportedLocales ?? [])
        {
            var code = LocalesDomain.Normalize(requested) ?? throw new DomainValidationExceptionDomain($"Unknown language '{requested}'.");
            if (!supported.Contains(code)) supported.Add(code);
        }
        if (supported.Count > 0 && !supported.Contains(defaultLocale))
            throw new DomainValidationExceptionDomain("The default language must be one of the offered languages.");
        // Keep the shipped order so the language picker is stable.
        supported = LocalesDomain.Codes.Where(supported.Contains).ToList();
        return new LocalizationPolicyDomain { DefaultLocale = defaultLocale, SupportedLocales = supported.Count == LocalesDomain.Codes.Count ? [] : supported };
    }
}
