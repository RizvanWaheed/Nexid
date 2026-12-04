using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Nexid.Protocol.Radius.Domain;

namespace Nexid.Protocol.Radius.Infrastructure.Protocol;

/// <summary>RFC 2865 packet with RFC 3579 Message-Authenticator handling.</summary>
public sealed class RadiusPacketProtocol
{
    public const int MaxLength = 4096;
    private const int HeaderLength = 20;

    public RadiusCode Code { get; init; }
    public byte Identifier { get; init; }
    public byte[] Authenticator { get; init; } = new byte[16];
    public List<RadiusAttributeProtocol> Attributes { get; } = [];
    /// <summary>The raw datagram (inbound packets only), needed to verify Message-Authenticator.</summary>
    public byte[]? Raw { get; private init; }

    public static RadiusPacketProtocol? Parse(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderLength) return null;
        var length = BinaryPrimitives.ReadUInt16BigEndian(data[2..]);
        if (length < HeaderLength || length > MaxLength || length > data.Length) return null;
        var packet = new RadiusPacketProtocol { Code = (RadiusCode)data[0], Identifier = data[1], Authenticator = data[4..20].ToArray(), Raw = data[..length].ToArray() };
        var offset = HeaderLength;
        while (offset < length)
        {
            if (offset + 2 > length) return null;
            var type = data[offset];
            var attrLength = data[offset + 1];
            if (attrLength < 2 || offset + attrLength > length) return null;
            packet.Attributes.Add(new RadiusAttributeProtocol((RadiusAttributeType)type, data[(offset + 2)..(offset + attrLength)].ToArray()));
            offset += attrLength;
        }
        return packet;
    }

    public byte[]? Get(RadiusAttributeType type) => Attributes.FirstOrDefault(a => a.Type == type)?.Value;
    public string? GetString(RadiusAttributeType type) => Get(type) is { } v ? Encoding.UTF8.GetString(v) : null;

    /// <summary>RFC 2865 §5.2 User-Password decryption.</summary>
    public string? DecryptPassword(byte[] secret)
    {
        var cipher = Get(RadiusAttributeType.UserPassword);
        if (cipher is null || cipher.Length == 0 || cipher.Length % 16 != 0 || cipher.Length > 128) return null;
        var plain = new byte[cipher.Length];
        var previous = Authenticator;
        for (var i = 0; i < cipher.Length; i += 16)
        {
            var b = MD5.HashData(Concat(secret, previous));
            for (var j = 0; j < 16; j++) plain[i + j] = (byte)(cipher[i + j] ^ b[j]);
            previous = cipher[i..(i + 16)];
        }
        var end = Array.IndexOf(plain, (byte)0);
        try
        {
            return new UTF8Encoding(false, true).GetString(plain, 0, end < 0 ? plain.Length : end);
        }
        catch (DecoderFallbackException)
        {
            return null; // wrong shared secret produces garbage
        }
    }

    /// <summary>Verifies the request's Message-Authenticator (HMAC-MD5 over the packet with the attribute zeroed). False when absent.</summary>
    public bool VerifyMessageAuthenticator(byte[] secret)
    {
        if (Raw is null) return false;
        var offset = HeaderLength;
        while (offset + 2 <= Raw.Length)
        {
            var type = Raw[offset];
            var len = Raw[offset + 1];
            if (len < 2) return false;
            if (type == (byte)RadiusAttributeType.MessageAuthenticator)
            {
                if (len != 18) return false;
                var received = Raw[(offset + 2)..(offset + 18)];
                var copy = (byte[])Raw.Clone();
                Array.Clear(copy, offset + 2, 16);
                return CryptographicOperations.FixedTimeEquals(HMACMD5.HashData(secret, copy), received);
            }
            offset += len;
        }
        return false;
    }

    /// <summary>
    /// Builds a response: Message-Authenticator first (BlastRADIUS mitigation), computed with the request authenticator in
    /// the header, then the Response Authenticator = MD5(Code|ID|Length|RequestAuth|Attributes|Secret).
    /// </summary>
    public static byte[] Response(RadiusCode code, RadiusPacketProtocol request, IEnumerable<RadiusAttributeProtocol> attributes, byte[] secret)
    {
        var attrs = new List<RadiusAttributeProtocol> { new(RadiusAttributeType.MessageAuthenticator, new byte[16]) };
        attrs.AddRange(attributes.Where(a => a.Type != RadiusAttributeType.MessageAuthenticator));
        var length = HeaderLength + attrs.Sum(a => 2 + a.Value.Length);
        if (length > MaxLength) throw new InvalidOperationException("RADIUS response too large.");

        var buffer = new byte[length];
        buffer[0] = (byte)code;
        buffer[1] = request.Identifier;
        BinaryPrimitives.WriteUInt16BigEndian(buffer.AsSpan(2), (ushort)length);
        request.Authenticator.CopyTo(buffer, 4);
        var offset = HeaderLength;
        foreach (var a in attrs)
        {
            buffer[offset] = (byte)a.Type;
            buffer[offset + 1] = (byte)(2 + a.Value.Length);
            a.Value.CopyTo(buffer, offset + 2);
            offset += 2 + a.Value.Length;
        }
        HMACMD5.HashData(secret, buffer).CopyTo(buffer, HeaderLength + 2);
        MD5.HashData(Concat(buffer, secret)).CopyTo(buffer, 4);
        return buffer;
    }

    private static byte[] Concat(byte[] a, byte[] b)
    {
        var r = new byte[a.Length + b.Length];
        a.CopyTo(r, 0);
        b.CopyTo(r, a.Length);
        return r;
    }

    /// <summary>Splits text into ≤253-byte attribute values (Reply-Message, Filter-Id, Class).</summary>
    public static IEnumerable<RadiusAttributeProtocol> Text(RadiusAttributeType type, string value)
    {
        var bytes = Encoding.UTF8.GetBytes(value);
        for (var i = 0; i < bytes.Length; i += 253) yield return new RadiusAttributeProtocol(type, bytes[i..Math.Min(bytes.Length, i + 253)]);
    }
}
