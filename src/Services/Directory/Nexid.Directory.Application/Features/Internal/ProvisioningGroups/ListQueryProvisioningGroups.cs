using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/query</c>: Query groups (SCIM filter).</summary>
public sealed record ListQueryProvisioningGroups(ProvisioningQueryContracts Q) : IQueryCqrs<ProvisionedGroupPageContracts>;
