namespace Nexid.Protocol.OAuth.Application.Contracts;

/// <summary>An answer given on a phone (OTP service, device-signed): the request, the user, approve or deny.</summary>
public sealed record CibaInternalDecisionContracts(Guid UserId, bool Approve, string Via);
