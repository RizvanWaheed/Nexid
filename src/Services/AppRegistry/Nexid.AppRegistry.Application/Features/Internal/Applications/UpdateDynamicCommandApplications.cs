using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>PUT <c>/internal/applications/{id:guid}/dynamic</c>: Update a self-registered application.</summary>
public sealed record UpdateDynamicCommandApplications(Guid Id, UpdateDynamicAppRequestContracts Request) : ICommandCqrs<OutcomeCqrs>;
