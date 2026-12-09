using Nexid.Common.SharedKernel;

namespace Nexid.Auth.Biometric.Domain;

/// <summary>A user's enrolled biometric modality, projected from the modality services' enrollment events.</summary>
public sealed class BiometricFactor : ITenantOwnedDomain
{
    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public Guid UserId { get; set; }
    public required string Modality { get; set; }
    public DateTimeOffset EnrolledAt { get; set; }
    public DateTimeOffset? LastUsedAt { get; set; }

    /// <summary>The method name the session service lists for second factors: <c>biometric:{modality}</c>.</summary>
    public string Method => MethodOf(Modality);

    public static string MethodOf(string modality) => "biometric:" + modality;
}
