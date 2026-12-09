namespace Nexid.Auth.Otp.Domain;

public enum PushChallengeStatus
{
    Pending = 0,
    Approved = 1,
    Denied = 2,
    Expired = 3,
}
