namespace Nexid.Auth.Password.Application.Contracts;

public sealed record ChangePasswordRequestContracts(string? CurrentPassword, string NewPassword);
