using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users/{id:guid}/replace</c>: Replace user (SCIM).</summary>
public sealed record ReplaceCommandProvisioningUsers(Guid Id, ProvisionUserRequestContracts R) : ICommandCqrs<ProvisionedUserContracts>;
