using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/register</c>: Self-register an account.</summary>
public sealed record RegisterCommandPasswordSignIn(RegisterRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
