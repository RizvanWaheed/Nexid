namespace Nexid.Auth.Password.Application.Contracts;

public sealed record RegisterRequestContracts(string Email, string Password, string? DisplayName, bool AcceptTerms, string? Locale = null);
