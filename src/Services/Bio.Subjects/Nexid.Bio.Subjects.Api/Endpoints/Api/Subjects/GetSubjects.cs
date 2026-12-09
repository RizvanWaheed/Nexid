using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Subjects.Application.Contracts;
using Nexid.Bio.Subjects.Application.Features.Subjects;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Subjects.Api.Endpoints.Api.Subjects;

/// <summary>GET <c>/v1/biometrics/subjects/{id}</c>.</summary>
public sealed class GetSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetQuerySubjects(id), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
