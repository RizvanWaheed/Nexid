using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>POST <c>/internal/users/brief</c>: Get brief user records.</summary>
public sealed record QueryBriefQueryUsers(UserIdsRequestContracts Request) : IQueryCqrs<IEnumerable<UserBriefDtoContracts>>;
