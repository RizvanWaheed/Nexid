namespace Nexid.Bio.Security;

public sealed class TemplateProtectionOptionsSecurity
{
    public const string SectionName = "Nexid:Biometrics:TemplateProtection";

    /// <summary>Key used for new templates. Older keys stay in <see cref="Keys"/> until templates are rewrapped.</summary>
    public string ActiveKeyId { get; set; } = string.Empty;

    /// <summary>Key id → base64-encoded 256-bit key. Source from Azure Key Vault / HSM-backed secret store in production.</summary>
    public Dictionary<string, string> Keys { get; set; } = new(StringComparer.Ordinal);

    /// <summary>
    /// How often the service re-encrypts, across every organisation, templates still on an older key (0 = never;
    /// administrators can still re-encrypt their own organisation from the console).
    /// </summary>
    public TimeSpan RewrapInterval { get; set; } = TimeSpan.FromMinutes(10);
}
