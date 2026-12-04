using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Account.Passwords;

/// <summary>POST <c>/api/account/password</c>: Change my password.</summary>
public sealed record ChangeCommandPasswords(ChangePasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
