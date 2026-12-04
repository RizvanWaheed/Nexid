using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/forgot</c>: Request a password reset e-mail.</summary>
public sealed record ForgotCommandPasswordSignIn(ForgotPasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
