namespace Nexid.Protocol.LdapServer.Infrastructure.Protocol;

/// <summary>Malformed PDU: the connection is closed with a Notice of Disconnection.</summary>
public sealed class LdapProtocolExceptionProtocol(string message, Exception? inner = null) : Exception(message, inner);
