namespace Nexid.Protocol.LdapServer.Infrastructure.Protocol;

/// <summary>Reads one complete BER-encoded LDAPMessage (SEQUENCE with definite length) from a stream.</summary>
public static class LdapFramingProtocol
{
    public static async Task<byte[]?> ReadPduAsync(Stream stream, int maxBytes, CancellationToken ct)
    {
        var header = new byte[6];
        if (await stream.ReadAsync(header.AsMemory(0, 1), ct) == 0) return null; // orderly close
        if (header[0] != 0x30) throw new LdapProtocolExceptionProtocol("Expected an LDAPMessage SEQUENCE.");
        await stream.ReadExactlyAsync(header.AsMemory(1, 1), ct);
        int length, headerLength;
        if ((header[1] & 0x80) == 0)
        {
            length = header[1];
            headerLength = 2;
        }
        else
        {
            var count = header[1] & 0x7F;
            if (count is 0 or > 4) throw new LdapProtocolExceptionProtocol("Unsupported length encoding.");
            await stream.ReadExactlyAsync(header.AsMemory(2, count), ct);
            length = 0;
            for (var i = 0; i < count; i++) length = (length << 8) | header[2 + i];
            headerLength = 2 + count;
        }
        if (length < 0 || length > maxBytes) throw new LdapProtocolExceptionProtocol("Message too large.");
        var pdu = new byte[headerLength + length];
        header.AsSpan(0, headerLength).CopyTo(pdu);
        await stream.ReadExactlyAsync(pdu.AsMemory(headerLength), ct);
        return pdu;
    }
}
