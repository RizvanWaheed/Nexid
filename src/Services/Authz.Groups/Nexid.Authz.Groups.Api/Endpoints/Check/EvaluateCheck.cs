using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Hosting;
using Nexid.Authz.Groups.Application.Contracts;
using Nexid.Authz.Groups.Application.Features.Check;
using Nexid.Authz.Groups.Application.Features.Grants;
using Nexid.Authz.Groups.Application.Features.Groups;
using Nexid.Authz.Groups.Application.Features.Members;
using Nexid.Authz.Groups.Application.Features.Subjects;
using Nexid.Authz.Groups.Application.Features.Sync;
using Nexid.Common.Hosting;

namespace Nexid.Authz.Groups.Api.Endpoints.Check;

/// <summary>POST <c>/v1/groups/check</c>: Evaluate a request with group grants only</summary>
public sealed class EvaluateCheck : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app) =>
        app.Check()
            .MapPost("/check", (EngineCheckRequestContracts request, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new CheckQueryCheck(request), ct))
            .WithName("groups.check")
            .WithSummary("Evaluate a request with group grants only");
}
