namespace Nexid.Protocol.Saml.Domain;

/// <summary>Replay cache entry (issuer + assertion id), kept until the assertion would have expired. Cluster-wide via the database.</summary>
public sealed class ConsumedAssertion
{
    public required string Key { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
}
