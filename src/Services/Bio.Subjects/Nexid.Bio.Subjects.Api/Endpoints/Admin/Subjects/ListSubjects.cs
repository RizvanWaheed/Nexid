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

namespace Nexid.Bio.Subjects.Api.Endpoints.Admin.Subjects;

/// <summary>GET <c>/api/admin/biometrics/subjects</c>: search and page.</summary>
public sealed class ListSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/biometrics/subjects");
        group.MapGet("/", (string? search, string? externalId, bool? linkedToUser, int? skip, int? take, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ListQuerySubjects(search, externalId, linkedToUser, skip ?? 0, take ?? 50), ct));
    }
}
