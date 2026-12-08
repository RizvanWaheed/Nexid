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

namespace Nexid.Bio.Endpoints.Api.Templates;

/// <summary>GET <c>/v1/biometrics/{slug}/subjects/{subjectId}/templates</c>: template metadata.</summary>
public sealed class ListTemplates : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup(app.ModalityPrefix("/v1/biometrics"));
        group.MapGet("/subjects/{subjectId:guid}/templates", (Guid subjectId, IDispatcherCqrs dispatcher, CancellationToken ct) => dispatcher.QueryAsync(new ListQueryTemplates(subjectId), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
