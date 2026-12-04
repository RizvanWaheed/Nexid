namespace Nexid.Protocol.Radius.Domain;

/// <summary>How a second factor is collected when the application's policy requires MFA.</summary>
public enum RadiusMfaMode
{
    /// <summary>Access-Challenge after the password ("Enter the 6-digit code"); needs a NAS that supports challenges (most VPNs).</summary>
    Challenge,
    /// <summary>The 6-digit code is appended to the password in a single Access-Request (NAS without challenge support).</summary>
    AppendedCode,
}
