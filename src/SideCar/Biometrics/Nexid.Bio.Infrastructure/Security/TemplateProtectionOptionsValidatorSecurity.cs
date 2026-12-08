using Microsoft.Extensions.Options;
using Nexid.Bio.Domain;

namespace Nexid.Bio.Security;

internal sealed class TemplateProtectionOptionsValidatorSecurity : IValidateOptions<TemplateProtectionOptionsSecurity>
{
    public ValidateOptionsResult Validate(string? name, TemplateProtectionOptionsSecurity options)
    {
        var failures = new List<string>();
        if (string.IsNullOrWhiteSpace(options.ActiveKeyId))
        {
            failures.Add("Nexid:Biometrics:TemplateProtection:ActiveKeyId is required.");
        }
        else if (!options.Keys.ContainsKey(options.ActiveKeyId))
        {
            failures.Add($"Active key '{options.ActiveKeyId}' is not present in Nexid:Biometrics:TemplateProtection:Keys.");
        }

        foreach (var (id, encoded) in options.Keys)
        {
            if (id.Length is 0 or > BiometricTemplate.KeyIdMaxLength)
            {
                failures.Add($"Key id '{id}' must be 1–{BiometricTemplate.KeyIdMaxLength} characters.");
            }

            var buffer = new byte[64];
            if (!Convert.TryFromBase64String(encoded ?? string.Empty, buffer, out var written) || written != 32)
            {
                failures.Add($"Key '{id}' must be a base64-encoded 32-byte (AES-256) key.");
            }
        }

        return failures.Count > 0 ? ValidateOptionsResult.Fail(failures) : ValidateOptionsResult.Success;
    }
}
