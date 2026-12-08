using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Bio.Hosting;
using Nexid.Bio.Security;
using Nexid.Common.Cqrs;
using Nexid.Common.Hosting;
using Nexid.Bio.Subjects.Application.Features.Subjects;

namespace Nexid.Bio.Subjects.Api.Endpoints.Api.Subjects;

/// <summary>GET <c>/v1/biometrics/subjects/lookup?externalId=</c>: the subject with an external id.</summary>
public sealed class LookupSubjects : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapBiometricApiGroup("/v1/biometrics/subjects");
        group.MapGet("/lookup", (string externalId, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new LookupQuerySubjects(externalId), ct))
            .RequireAuthorization(BiometricPoliciesSecurity.Read);
    }
}
