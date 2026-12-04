using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/validate</c>: Validate.</summary>
public sealed record ValidateCommandPasswords(ValidatePasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
