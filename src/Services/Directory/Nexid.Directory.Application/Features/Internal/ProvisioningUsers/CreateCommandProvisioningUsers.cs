using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningUsers;

/// <summary>POST <c>/internal/provisioning/users</c>: Create user (SCIM).</summary>
public sealed record CreateCommandProvisioningUsers(ProvisionUserRequestContracts R) : ICommandCqrs<ProvisionedUserContracts>;
