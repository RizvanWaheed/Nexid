namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An OAuth protocol answer: status, JSON body (or none) and an optional <c>WWW-Authenticate</c> challenge.</summary>
public sealed record ProtocolResultContracts(int Status, object? Body, string? WwwAuthenticate = null)
{
    public static ProtocolResultContracts Error(int status, string error, string description, string? challenge = null) =>
        new(status, new Dictionary<string, string> { ["error"] = error, ["error_description"] = description }, challenge);
}
