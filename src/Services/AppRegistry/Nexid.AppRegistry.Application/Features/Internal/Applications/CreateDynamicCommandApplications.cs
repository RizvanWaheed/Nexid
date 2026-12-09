using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>POST <c>/internal/applications/dynamic</c>: Create the application of a self-registered client.</summary>
public sealed record CreateDynamicCommandApplications(CreateDynamicAppRequestContracts Request) : ICommandCqrs<DynamicAppDtoContracts>;
