using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>GET <c>/internal/provisioning/groups/{id:guid}</c>: Get group (SCIM).</summary>
public sealed record GetByIdQueryProvisioningGroups(Guid Id) : IQueryCqrs<OutcomeCqrs>;
