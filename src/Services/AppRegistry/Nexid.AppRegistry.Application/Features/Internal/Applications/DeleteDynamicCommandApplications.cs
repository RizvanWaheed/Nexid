using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>DELETE <c>/internal/applications/{id:guid}/dynamic</c>: Delete a self-registered application.</summary>
public sealed record DeleteDynamicCommandApplications(Guid Id) : ICommandCqrs<OutcomeCqrs>;
