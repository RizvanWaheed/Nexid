using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/reset</c>: Reset password with a token.</summary>
public sealed record ResetCommandPasswordSignIn(ResetPasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
