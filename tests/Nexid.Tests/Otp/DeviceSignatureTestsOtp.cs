using System.Security.Cryptography;
using System.Text;
using Nexid.Auth.Otp.Application.Services;
using Nexid.Auth.Otp.Domain;

namespace Nexid.Tests.Otp;

/// <summary>Phone-app requests are signed with the device's P-256 key, fresh, and never replayed.</summary>
public sealed class DeviceSignatureTestsOtp
{
    private static (ECDsa Key, string Spki) NewDevice()
    {
        var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        return (key, Convert.ToBase64String(key.ExportSubjectPublicKeyInfo()));
    }

    private static string Sign(ECDsa key, string message, DSASignatureFormat format) =>
        Convert.ToBase64String(key.SignData(Encoding.UTF8.GetBytes(message), HashAlgorithmName.SHA256, format));

    [Fact]
    public void Accepts_raw_and_der_signatures_of_the_exact_message()
    {
        var (key, spki) = NewDevice();
        using var _ = key;
        var device = Guid.NewGuid();
        var message = DeviceSignatureServices.ChallengesMessage(device, 1_700_000_000_000);
        Assert.True(DeviceSignatureServices.IsValidPublicKey(spki));
        Assert.True(DeviceSignatureServices.Verify(spki, message, Sign(key, message, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        Assert.True(DeviceSignatureServices.Verify(spki, message, Sign(key, message, DSASignatureFormat.Rfc3279DerSequence)));
        Assert.False(DeviceSignatureServices.Verify(spki, DeviceSignatureServices.ChallengesMessage(device, 1_700_000_000_001),
            Sign(key, message, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
    }

    [Fact]
    public void Rejects_other_keys_and_garbage()
    {
        var (key, _) = NewDevice();
        var (other, otherSpki) = NewDevice();
        using var a = key;
        using var b = other;
        var message = DeviceSignatureServices.RespondMessage(Guid.NewGuid(), Guid.NewGuid(), true, 42, 1);
        Assert.False(DeviceSignatureServices.Verify(otherSpki, message, Sign(key, message, DSASignatureFormat.IeeeP1363FixedFieldConcatenation)));
        Assert.False(DeviceSignatureServices.Verify(otherSpki, message, "not-base64!"));
        Assert.False(DeviceSignatureServices.Verify(otherSpki, message, null));
        Assert.False(DeviceSignatureServices.IsValidPublicKey("AAAA"));
        Assert.False(DeviceSignatureServices.IsValidPublicKey(null));
    }

    [Fact]
    public void Approval_and_denial_sign_different_messages()
    {
        var challenge = Guid.NewGuid();
        var device = Guid.NewGuid();
        Assert.NotEqual(DeviceSignatureServices.RespondMessage(challenge, device, true, 42, 1), DeviceSignatureServices.RespondMessage(challenge, device, false, 42, 1));
        Assert.NotEqual(DeviceSignatureServices.RespondMessage(challenge, device, true, 42, 1), DeviceSignatureServices.RespondMessage(challenge, device, true, 43, 1));
    }

    [Theory]
    [InlineData(10_000, 9_000, 10_000, true)]
    [InlineData(10_000, 10_000, 10_000, false)]  // replay of the last request
    [InlineData(9_999, 10_000, 10_000, false)]   // older than the last request
    [InlineData(10_000, 0, 400_000, false)]      // outside the clock skew
    [InlineData(10_001, 10_000, 10_000, true)]   // a millisecond later is enough (frequent polling)
    public void Requests_must_be_fresh_and_newer(long timestamp, long last, long nowMs, bool fresh) =>
        Assert.Equal(fresh, DeviceSignatureServices.IsFresh(timestamp, last, DateTimeOffset.FromUnixTimeMilliseconds(nowMs), TimeSpan.FromMinutes(5)));

    [Fact]
    public void Number_matching_offers_the_right_number_and_two_stable_decoys()
    {
        for (var i = 0; i < 200; i++)
        {
            var challenge = new PushChallenge { Number = Random.Shared.Next(10, 100) };
            var choices = PushService.Choices(challenge);
            Assert.Equal(3, choices.Count);
            Assert.Contains(challenge.Number, choices);
            Assert.Equal(3, choices.Distinct().Count());
            Assert.All(choices, n => Assert.InRange(n, 10, 99));
            Assert.Equal(choices, PushService.Choices(challenge));
        }
    }
}
