using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/verify</c>: Sign in with password.</summary>
public sealed record SignInCommandPasswordSignIn(VerifyPasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
