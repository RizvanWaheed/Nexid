using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>GET <c>/internal/provisioning/users/{id:guid}</c>: Get user (SCIM).</summary>
public sealed record GetByIdQueryProvisioningUsers(Guid Id) : IQueryCqrs<OutcomeCqrs>;
