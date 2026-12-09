namespace Nexid.Protocol.OAuth.Application.Contracts;

public sealed record CibaPolicyInputContracts(bool Enabled, bool Push, bool Email, bool Sms, bool Account, bool RequireBindingMessage, int DefaultExpirySeconds);
