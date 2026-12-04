using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.ProvisioningGroups;

/// <summary>POST <c>/internal/provisioning/groups/{id:guid}/replace</c>: Replace group (SCIM).</summary>
public sealed record ReplaceCommandProvisioningGroups(Guid Id, ProvisionGroupRequestContracts R) : ICommandCqrs<ProvisionedGroupContracts>;
