using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>GET <c>/internal/users/{id:guid}</c>: Get user.</summary>
public sealed record GetByIdQueryUsers(Guid Id) : IQueryCqrs<OutcomeCqrs>;
