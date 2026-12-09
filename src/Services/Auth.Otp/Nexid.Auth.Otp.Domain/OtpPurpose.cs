namespace Nexid.Auth.Otp.Domain;

/// <summary>What a challenge proves once answered.</summary>
public enum OtpPurpose
{
    /// <summary>Passwordless first factor: an e-mail code or magic link.</summary>
    SignIn = 0,
    /// <summary>Second factor of a pending sign-in or step-up.</summary>
    Mfa = 1,
    /// <summary>Confirms a phone number the user is adding.</summary>
    Enrollment = 2,
}
