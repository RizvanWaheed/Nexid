using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Password.Application.Features.Internal.Passwords;

/// <summary>GET <c>/internal/passwords/{userId:guid}/exists</c>: Does the user have a password.</summary>
public sealed record HasPasswordQueryPasswords(Guid UserId) : IQueryCqrs<BoolDtoContracts>;
