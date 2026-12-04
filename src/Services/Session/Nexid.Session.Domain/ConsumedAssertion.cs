namespace Nexid.Session.Domain;

/// <summary>Replay protection: each factor assertion (jti) is accepted once.</summary>
public sealed class ConsumedAssertion
{
    public required string TokenId { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
