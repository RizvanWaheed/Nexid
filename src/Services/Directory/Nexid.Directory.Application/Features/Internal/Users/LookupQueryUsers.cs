using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>GET <c>/internal/users/lookup</c>: Look up a user by name or e-mail.</summary>
public sealed record LookupQueryUsers(string Login) : IQueryCqrs<OutcomeCqrs>;
