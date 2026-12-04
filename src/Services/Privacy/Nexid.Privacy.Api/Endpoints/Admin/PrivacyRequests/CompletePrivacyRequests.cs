using System.Text;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Contracts;
using Nexid.Privacy.Application.Features.Admin.PrivacyRequests;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Admin.PrivacyRequests;

/// <summary>POST <c>/api/admin/privacy/requests/{id:guid}/complete</c>: Complete a privacy request.</summary>
public sealed class CompletePrivacyRequests : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup("/api/admin/privacy/requests");
        group.MapPost("/{id:guid}/complete", (Guid id, NotesInputContracts input, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new CompleteCommandPrivacyRequests(id, input), ct));
    }
}
