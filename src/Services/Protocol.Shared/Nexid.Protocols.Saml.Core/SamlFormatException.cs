namespace Nexid.Protocols.Saml.Core;

/// <summary>A SAML message is malformed, unsigned when it must be signed, or fails validation.</summary>
public sealed class SamlFormatException(string message, Exception? inner = null) : Exception(message, inner);
