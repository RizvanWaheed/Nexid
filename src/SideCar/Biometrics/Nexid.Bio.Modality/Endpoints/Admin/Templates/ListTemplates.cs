using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Auth.Hosting;
using Nexid.Auth.Security;
using Nexid.Bio.Features.Templates;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Bio.Services;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;

namespace Nexid.Bio.Endpoints.Admin.Templates;

/// <summary>GET <c>/api/admin/biometrics/{slug}/subjects/{subjectId}/templates</c>.</summary>
public sealed class ListTemplates : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapAdminGroup(app.ModalityPrefix("/api/admin/biometrics"));
        group.MapGet("/subjects/{subjectId:guid}/templates", (Guid subjectId, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListQueryTemplates(subjectId), ct));
    }
}
