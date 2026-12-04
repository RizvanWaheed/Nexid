using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using Nexid.Protocol.Radius.Domain;
using Nexid.Protocol.Radius.Infrastructure.Protocol;
using Nexid.Common.SharedKernel;

namespace Nexid.Tests.Radius;

public sealed class RadiusPacketTestsRadius
{
    private static readonly byte[] Secret = Encoding.UTF8.GetBytes("a-long-shared-secret-1234");

    /// <summary>Builds an Access-Request as a NAS would: RFC 2865 §5.2 password hiding + RFC 3579 Message-Authenticator.</summary>
    private static byte[] AccessRequest(string user, string password, bool withMessageAuthenticator)
    {
        var authenticator = RandomNumberGenerator.GetBytes(16);
        var padded = new byte[(Encoding.UTF8.GetByteCount(password) + 15) / 16 * 16];
        Encoding.UTF8.GetBytes(password).CopyTo(padded, 0);
        var hidden = new byte[padded.Length];
        var previous = authenticator;
        for (var i = 0; i < padded.Length; i += 16)
        {
            var b = MD5.HashData(Secret.Concat(previous).ToArray());
            for (var j = 0; j < 16; j++) hidden[i + j] = (byte)(padded[i + j] ^ b[j]);
            previous = hidden[i..(i + 16)];
        }

        var attrs = new List<byte>();
        void Add(byte type, byte[] value)
        {
            attrs.Add(type);
            attrs.Add((byte)(value.Length + 2));
            attrs.AddRange(value);
        }
        Add(1, Encoding.UTF8.GetBytes(user));
        Add(2, hidden);
        if (withMessageAuthenticator) Add(80, new byte[16]);

        var packet = new byte[20 + attrs.Count];
        packet[0] = 1;
        packet[1] = 42;
        BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2), (ushort)packet.Length);
        authenticator.CopyTo(packet, 4);
        attrs.CopyTo(packet, 20);
        if (withMessageAuthenticator) HMACMD5.HashData(Secret, packet).CopyTo(packet, packet.Length - 16);
        return packet;
    }

    [Theory]
    [InlineData("hunter2")]
    [InlineData("a-password-longer-than-sixteen-bytes")]
    [InlineData("pässwörd")]
    public void Password_is_recovered(string password)
    {
        var packet = RadiusPacketProtocol.Parse(AccessRequest("alice", password, true))!;
        Assert.Equal("alice", packet.GetString(RadiusAttributeType.UserName));
        Assert.Equal(password, packet.DecryptPassword(Secret));
        Assert.True(packet.VerifyMessageAuthenticator(Secret));
        Assert.False(packet.VerifyMessageAuthenticator(Encoding.UTF8.GetBytes("wrong-secret-xxxxxxxxx")));
    }

    [Fact]
    public void Missing_message_authenticator_does_not_verify() =>
        Assert.False(RadiusPacketProtocol.Parse(AccessRequest("alice", "pw", false))!.VerifyMessageAuthenticator(Secret));

    [Fact]
    public void Response_authenticator_and_message_authenticator_are_correct()
    {
        var request = RadiusPacketProtocol.Parse(AccessRequest("alice", "pw", true))!;
        var response = RadiusPacketProtocol.Response(RadiusCode.AccessAccept, request, RadiusPacketProtocol.Text(RadiusAttributeType.FilterId, "vpn-admins"), Secret);

        Assert.Equal((byte)RadiusCode.AccessAccept, response[0]);
        Assert.Equal(request.Identifier, response[1]);
        Assert.Equal((byte)RadiusAttributeType.MessageAuthenticator, response[20]); // first attribute

        // Response Authenticator = MD5(Code+ID+Length+RequestAuth+Attributes+Secret)
        var check = (byte[])response.Clone();
        request.Authenticator.CopyTo(check, 4);
        Assert.Equal(MD5.HashData(check.Concat(Secret).ToArray()), response[4..20]);

        // Message-Authenticator is computed with the request authenticator and itself zeroed.
        var zeroed = (byte[])check.Clone();
        Array.Clear(zeroed, 22, 16);
        Assert.Equal(HMACMD5.HashData(Secret, zeroed), response[22..38]);
    }

    [Fact]
    public void Malformed_packets_are_dropped()
    {
        Assert.Null(RadiusPacketProtocol.Parse(new byte[10]));
        var packet = AccessRequest("alice", "pw", false);
        packet[21] = 200; // attribute length past the end
        Assert.Null(RadiusPacketProtocol.Parse(packet));
    }

    [Fact]
    public void Client_address_validation()
    {
        var client = new RadiusClient { Name = "vpn", Address = "10.1.2.0/24", ProtectedSecret = "x" };
        client.Validate("a-long-shared-secret-1234");
        Assert.True(client.Network.Contains(System.Net.IPAddress.Parse("10.1.2.77")));
        var broad = new RadiusClient { Name = "vpn", Address = "10.0.0.0/8", ProtectedSecret = "x" };
        Assert.Throws<Nexid.Common.SharedKernel.DomainValidationExceptionDomain>(() => broad.Validate(null));
    }
}
