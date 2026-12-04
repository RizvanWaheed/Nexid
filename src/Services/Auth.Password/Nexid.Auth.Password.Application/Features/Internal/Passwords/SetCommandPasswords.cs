using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>POST <c>/internal/passwords/{userId:guid}</c>: Set initial password.</summary>
public sealed record SetCommandPasswords(Guid UserId, SetPasswordRequestContracts Req) : ICommandCqrs<OutcomeCqrs>;
