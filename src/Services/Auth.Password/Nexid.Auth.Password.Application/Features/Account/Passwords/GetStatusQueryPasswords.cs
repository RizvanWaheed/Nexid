using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Account.Passwords;

/// <summary>GET <c>/api/account/password</c>: Get password status.</summary>
public sealed record GetStatusQueryPasswords : IQueryCqrs<PasswordStatusResponseContracts>;
