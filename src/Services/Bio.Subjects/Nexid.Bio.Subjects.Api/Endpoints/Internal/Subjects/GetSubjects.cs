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

namespace Nexid.Bio.Subjects.Api.Endpoints.Internal.Subjects;

/// <summary>GET <c>/internal/biometrics/subjects/{id}</c>: replica seeding by the modality services.</summary>
public sealed class GetSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/biometrics/subjects");
        group.MapGet("/{id:guid}", (Guid id, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new GetQuerySubjects(id), ct));
    }
}
