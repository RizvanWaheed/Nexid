namespace Nexid.Auth.Otp.Application.Contracts;

/// <summary>How the user was reached: phones notified, e-mail sent, SMS sent.</summary>
public sealed record ApprovalNotifyResultContracts(int PushDevices, bool Email, bool Sms);
