using Nexid.Auth.Password.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Public.PasswordSignIn;

/// <summary>POST <c>/api/auth/password/confirm-email</c>: Confirm e-mail address.</summary>
public sealed record ConfirmEmailCommandPasswordSignIn(ConfirmEmailRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
