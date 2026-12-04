using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>POST <c>/internal/applications/reference</c>: Create the tenant reference application.</summary>
public sealed record CreateReferenceCommandApplications(CreateReferenceAppRequestContracts Request) : ICommandCqrs<ReferenceAppDtoContracts>;
