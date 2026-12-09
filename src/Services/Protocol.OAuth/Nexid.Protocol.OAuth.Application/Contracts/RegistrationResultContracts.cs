namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>
/// An RFC 7591/7592 answer: the HTTP status and the JSON body (client information, or <c>{"error", "error_description"}</c>),
/// with a <c>WWW-Authenticate</c> value for 401s.
/// </summary>
public sealed record RegistrationResultContracts(int Status, object? Body, string? WwwAuthenticate = null)
{
    public static RegistrationResultContracts Error(int status, string error, string description, string? challenge = null) =>
        new(status, new Dictionary<string, string> { ["error"] = error, ["error_description"] = description }, challenge);
}
