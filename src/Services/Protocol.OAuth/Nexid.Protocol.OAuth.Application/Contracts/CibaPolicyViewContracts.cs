namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An organisation's CIBA rules, with the installation's switch and limits (read-only here).</summary>
public sealed record CibaPolicyViewContracts(bool Enabled, bool Push, bool Email, bool Sms, bool Account, bool RequireBindingMessage, int DefaultExpirySeconds,
    bool InstallationEnabled, int MaxExpirySeconds, int Interval, int MaxPendingPerUser, string Endpoint);
