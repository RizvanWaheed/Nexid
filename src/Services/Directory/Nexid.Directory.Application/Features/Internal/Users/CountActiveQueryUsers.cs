using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Users;

/// <summary>GET <c>/internal/users/count-active</c>: Get count active.</summary>
public sealed record CountActiveQueryUsers(Guid? TenantId) : IQueryCqrs<CountDtoContracts>;
