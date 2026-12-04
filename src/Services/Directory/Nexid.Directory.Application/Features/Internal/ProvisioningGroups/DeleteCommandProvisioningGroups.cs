using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/delete</c>: Delete group (SCIM).</summary>
public sealed record DeleteCommandProvisioningGroups(Guid Id) : ICommandCqrs<OutcomeCqrs>;
