using Nexid.Common.SharedKernel;

namespace Nexid.Bio.Domain;

/// <summary>
/// One entry of a modality service's operation log: outcome, scores and reason, never biometric data. Feeds the
/// failed-verification lockout and the biometric reports; the tamper-evident trail is the Nexid audit service.
/// </summary>
public sealed class BiometricOperation : ITenantOwnedDomain
{
    public const int ReasonCodeMaxLength = 100;
    public const int ActorMaxLength = 200;

    public Guid Id { get; set; } = Guid.CreateVersion7();
    public Guid TenantId { get; set; }
    public BiometricOperationKindDomain Kind { get; set; }
    public BiometricModalityDomain Modality { get; set; }
    public Guid? SubjectId { get; set; }
    public Guid? MatchedSubjectId { get; set; }
    public MatchDecisionDomain? Decision { get; set; }
    public double? Score { get; set; }
    public double? Threshold { get; set; }
    public double? Quality { get; set; }
    public double? Liveness { get; set; }
    public string? ReasonCode { get; set; }
    public string? Actor { get; set; }
    public DateTimeOffset OccurredAt { get; set; }

    public static string? Truncate(string? value, int max) => value is null || value.Length <= max ? value : value[..max];
}
