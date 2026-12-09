using System.Security.Cryptography;
using System.Text;

namespace Nexid.Auth.Otp.Application.Services;

/// <summary>
/// Verifies requests signed by a registered phone: ECDSA P-256 with SHA-256 over a newline-separated message. Signatures
/// are accepted in IEEE P1363 (r‖s, 64 bytes: WebCrypto, Android <c>withECDSA</c> after conversion) or DER (Android
/// <c>SHA256withECDSA</c>, iOS <c>SecKeyCreateSignature</c>).
/// </summary>
public static class DeviceSignatureServices
{
    public static string ChallengesMessage(Guid deviceId, long timestamp) => $"challenges\n{deviceId:D}\n{timestamp}";

    public static string RespondMessage(Guid challengeId, Guid deviceId, bool approve, int? number, long timestamp) =>
        $"respond\n{challengeId:D}\n{deviceId:D}\n{(approve ? "approve" : "deny")}\n{number?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty}\n{timestamp}";

    public static string TokenMessage(Guid deviceId, string? pushToken, long timestamp) => $"token\n{deviceId:D}\n{pushToken ?? string.Empty}\n{timestamp}";

    /// <summary>True for a P-256 public key in SubjectPublicKeyInfo (DER, base64).</summary>
    public static bool IsValidPublicKey(string? spkiBase64)
    {
        if (string.IsNullOrWhiteSpace(spkiBase64)) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(spkiBase64), out _);
            return key.KeySize == 256;
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return false;
        }
    }

    public static bool Verify(string spkiBase64, string message, string? signatureBase64)
    {
        if (string.IsNullOrWhiteSpace(signatureBase64)) return false;
        try
        {
            using var key = ECDsa.Create();
            key.ImportSubjectPublicKeyInfo(Convert.FromBase64String(spkiBase64), out _);
            var signature = Convert.FromBase64String(signatureBase64);
            var data = Encoding.UTF8.GetBytes(message);
            var format = signature.Length == 64 ? DSASignatureFormat.IeeeP1363FixedFieldConcatenation : DSASignatureFormat.Rfc3279DerSequence;
            return key.VerifyData(data, signature, HashAlgorithmName.SHA256, format);
        }
        catch (Exception ex) when (ex is CryptographicException or FormatException)
        {
            return false;
        }
    }

    /// <summary>
    /// The request is fresh (its timestamp, in Unix milliseconds, within <paramref name="skew"/> of now) and newer than every
    /// request the device made before.
    /// </summary>
    public static bool IsFresh(long timestampMs, long lastTimestampMs, DateTimeOffset now, TimeSpan skew) =>
        timestampMs > lastTimestampMs && Math.Abs(now.ToUnixTimeMilliseconds() - timestampMs) <= (long)skew.TotalMilliseconds;
}
