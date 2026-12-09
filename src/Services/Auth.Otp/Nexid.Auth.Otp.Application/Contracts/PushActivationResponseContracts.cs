namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Uri">What the QR code encodes: <c>nexid-push://activate?origin=…&amp;tenant=…&amp;code=…</c>.</param>
public sealed record PushActivationResponseContracts(string Code, DateTimeOffset ExpiresAt, string Origin, string Tenant, string Uri);
