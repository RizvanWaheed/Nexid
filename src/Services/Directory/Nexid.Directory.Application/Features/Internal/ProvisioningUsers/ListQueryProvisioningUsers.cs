using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/query</c>: Query users (SCIM filter).</summary>
public sealed record ListQueryProvisioningUsers(ProvisioningQueryContracts Q) : IQueryCqrs<ProvisionedUserPageContracts>;
