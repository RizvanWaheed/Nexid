namespace Nexid.Auth.Password.Application.Contracts;

public sealed record ConfirmEmailRequestContracts(Guid UserId, string Token);
