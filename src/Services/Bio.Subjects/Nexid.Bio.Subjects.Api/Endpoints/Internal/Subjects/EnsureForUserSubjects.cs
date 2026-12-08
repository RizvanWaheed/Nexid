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

/// <summary>POST <c>/internal/biometrics/subjects/users/{userId}</c>: the subject of a user, created on first use.</summary>
public sealed class EnsureForUserSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal/biometrics/subjects");
        group.MapPost("/users/{userId:guid}", (Guid userId, HttpContext http, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new EnsureForUserCommandSubjects(userId, CallerSecurity.Of(http.User)), ct));
    }
}
