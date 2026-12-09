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

/// <summary>GET <c>/v1/biometrics/subjects/{id}/templates</c>: templates per modality.</summary>
public sealed class ListTemplatesSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapGet("/{id:guid}/templates", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListTemplatesQuerySubjects(id), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
