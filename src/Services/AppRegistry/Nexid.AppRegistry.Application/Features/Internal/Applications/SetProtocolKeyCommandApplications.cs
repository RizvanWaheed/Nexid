using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>POST <c>/internal/applications/{id:guid}/protocol-key</c>: Register the protocol key of an application.</summary>
public sealed record SetProtocolKeyCommandApplications(Guid Id, SetProtocolKeyRequestContracts Request) : ICommandCqrs<OutcomeCqrs>;
