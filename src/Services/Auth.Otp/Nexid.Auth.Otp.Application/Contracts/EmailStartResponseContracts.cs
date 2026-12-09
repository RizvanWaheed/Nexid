namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="FlowSecret">Kept by the browser (session storage): a same-browser magic link is redeemed with it.</param>
public sealed record EmailStartResponseContracts(Guid FlowId, string FlowSecret, int ResendAfterSeconds);
