using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups</c>: Create group (SCIM).</summary>
public sealed record CreateCommandProvisioningGroups(ProvisionGroupRequestContracts R) : ICommandCqrs<ProvisionedGroupContracts>;
