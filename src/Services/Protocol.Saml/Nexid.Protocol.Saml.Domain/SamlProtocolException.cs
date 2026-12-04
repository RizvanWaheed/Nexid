namespace Nexid.Protocol.Saml.Domain;

/// <summary>A request that is answered with a SAML status (Requester/Responder + sub-status) when a trusted endpoint is known.</summary>
public sealed class SamlProtocolException(string status, string message, string? subStatus = null) : Exception(message)
{
    public string Status { get; } = status;
    public string? SubStatus { get; } = subStatus;
}
