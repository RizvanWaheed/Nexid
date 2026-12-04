using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/{id:guid}/delete</c>: Delete user (SCIM).</summary>
public sealed record DeleteCommandProvisioningUsers(Guid Id) : ICommandCqrs<OutcomeCqrs>;
