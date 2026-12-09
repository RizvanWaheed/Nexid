namespace Nexid.Auth.Otp.Application.Contracts;

/// <param name="Phone">International format, e.g. <c>+92 300 1234567</c>.</param>
public sealed record SmsStartRequestContracts(string Phone, string? Locale);
