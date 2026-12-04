using Nexid.Common.Cqrs;
using Nexid.Directory.Application.Contracts;

namespace Nexid.Directory.Application.Features.Admin.Users;

/// <summary>GET <c>/api/admin/users/{id:guid}</c>: Get user.</summary>
public sealed record GetByIdQueryUsers(Guid Id) : IQueryCqrs<UserDetailViewContracts>;
