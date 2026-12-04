using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Internal.Applications;

/// <summary>POST <c>/internal/applications/{id:guid}/decide</c>: Policy decision for an application.</summary>
public sealed record DecideCommandApplications(Guid Id, AppPolicyRequestContracts Request) : ICommandCqrs<AppPolicyDecisionContracts>;
