using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>GET <c>/internal/users/{id:guid}/claims-data</c>: Get claim source data of user.</summary>
public sealed record GetClaimsDataQueryUsers(Guid Id, Guid ApplicationId) : IQueryCqrs<OutcomeCqrs>;
