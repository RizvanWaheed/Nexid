namespace Nexid.Auth.Password.Application.Contracts;

public sealed record ResetPasswordRequestContracts(Guid UserId, string Token, string Password);
