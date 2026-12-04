namespace Nexid.Auth.Password.Application.Contracts;

public sealed record ForgotPasswordRequestContracts(string Email, string? Locale = null);
