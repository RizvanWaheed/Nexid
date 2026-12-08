using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Domain;

/// <summary>
/// A tenant's biometric sign-in policy. Off until an administrator turns it on. Modalities are slugs of the bio-* services
/// (face, fingerprint, iris…). Identify-only sign-in (no login typed) is a separate, stricter opt-in.
/// </summary>
public sealed class BiometricLoginPolicy : ITenantOwnedDomain
{
    public const double MinIdentifyMargin = 0.0;
    public const double MaxIdentifyMargin = 0.5;

    public Guid TenantId { get; set; }
    public bool Enabled { get; set; }

    /// <summary>Modalities users may enroll and sign in with.</summary>
    public List<string> Modalities { get; set; } = ["face", "fingerprint", "iris"];

    /// <summary>Login + biometric (1:1) as the first factor.</summary>
    public bool AllowPrimary { get; set; } = true;

    /// <summary>Biometric as a second factor after a password, LDAP, social or SAML sign-in.</summary>
    public bool AllowMfa { get; set; } = true;

    /// <summary>Biometric alone (1:N search) as the first factor.</summary>
    public bool AllowIdentify { get; set; }

    /// <summary>Modalities allowed for identify-only sign-in (a subset of <see cref="Modalities"/>).</summary>
    public List<string> IdentifyModalities { get; set; } = ["face"];

    /// <summary>Identify-only: the best candidate must beat the runner-up by this score margin, otherwise sign-in is refused.</summary>
    public double IdentifyMargin { get; set; } = 0.05;

    /// <summary>Refuse matches whose capture carried no liveness (anti-spoofing) score, where the modality supports it.</summary>
    public bool RequireLiveness { get; set; } = true;

    /// <summary>Self-service enrollment from the account page (otherwise only administrators enroll, at a supervised station).</summary>
    public bool AllowSelfEnrollment { get; set; } = true;

    public DateTimeOffset UpdatedAt { get; set; }

    public static BiometricLoginPolicy Default(Guid tenantId) => new() { TenantId = tenantId };

    public void Validate(IReadOnlyCollection<string> knownModalities)
    {
        Modalities = Modalities.Select(m => m.Trim().ToLowerInvariant()).Where(m => m.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        IdentifyModalities = IdentifyModalities.Select(m => m.Trim().ToLowerInvariant()).Where(m => m.Length > 0).Distinct(StringComparer.Ordinal).ToList();
        var unknown = Modalities.Concat(IdentifyModalities).Where(m => !knownModalities.Contains(m)).ToList();
        if (unknown.Count > 0) throw new DomainValidationExceptionDomain($"Unknown modality: {string.Join(", ", unknown)}.");
        if (IdentifyModalities.Except(Modalities).Any()) throw new DomainValidationExceptionDomain("Identify-only modalities must also be enabled modalities.");
        if (IdentifyMargin is < MinIdentifyMargin or > MaxIdentifyMargin || double.IsNaN(IdentifyMargin))
            throw new DomainValidationExceptionDomain($"The identify margin must be between {MinIdentifyMargin} and {MaxIdentifyMargin}.");
        if (Enabled && Modalities.Count == 0) throw new DomainValidationExceptionDomain("Enable at least one modality.");
        if (Enabled && !AllowPrimary && !AllowMfa && !AllowIdentify) throw new DomainValidationExceptionDomain("Allow at least one way to use biometrics.");
        if (AllowIdentify && IdentifyModalities.Count == 0) throw new DomainValidationExceptionDomain("Choose at least one identify-only modality.");
    }

    public bool Allows(string modality) => Enabled && Modalities.Contains(modality, StringComparer.Ordinal);
}
