using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Privacy.Application.Features.Account.PrivacyExports;
using Nexid.Common.Hosting;

namespace Nexid.Privacy.Api.Endpoints.Account.PrivacyExports;

/// <summary>GET <c>/api/account/privacy/export</c>: Download my data.</summary>
/// <remarks>LGPD art. 18 V — immediate machine-readable portability export.</remarks>
public sealed class ExportPrivacyExports : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapUserGroup("/api/account/privacy");
        group.MapGet("/export", (IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.QueryAsync(new ExportQueryPrivacyExports(), ct).ToHttpResultAsync());
    }
}
