namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>How the user was reached: phones notified, e-mail sent, SMS sent.</summary>
public sealed record CibaNotifyResultContracts(int PushDevices, bool Email, bool Sms);
