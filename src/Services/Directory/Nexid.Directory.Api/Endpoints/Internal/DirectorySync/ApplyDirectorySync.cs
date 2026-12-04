using Nexid.Auth.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Auth.Hosting;
using Nexid.Directory.Application.Features.Internal.DirectorySync;
using Nexid.Common.Hosting;

namespace Nexid.Directory.Api.Endpoints.Internal.DirectorySync;

/// <summary>POST <c>/internal/directory-sync</c>: Apply an LDAP synchronisation batch.</summary>
public sealed class ApplyDirectorySync : IEndpointHosting
{
    public void MapEndpoint(IEndpointRouteBuilder app)
    {
        var group = app.MapInternalGroup("/internal");
        group.MapPost("/directory-sync", (DirectorySyncBatchContracts batch, IDispatcherCqrs dispatcher, CancellationToken ct) =>
            dispatcher.SendAsync(new ApplyCommandDirectorySync(batch), ct));
    }
}
