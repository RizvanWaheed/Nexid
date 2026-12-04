using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Nexid.Authz.Contracts;
using Nexid.Authz.Persistence;

namespace Nexid.Authz.Hosting;

/// <summary>Handlers of the history endpoints every service exposes on its management group.</summary>
public static class HistoryEndpointsHosting
{
    /// <summary><c>GET {prefix}/changes?after=&amp;limit=</c>: configuration changes after a revision.</summary>
    public static RouteHandlerBuilder MapChanges(this RouteGroupBuilder group) =>
        group.MapGet("/changes", (long? after, int? limit, IChangeLogPersistence log, CancellationToken ct) => log.ListAsync(after, limit ?? 100, ct))
            .WithSummary("Configuration changes after a revision (who changed what)");

    /// <summary><c>GET {prefix}/revision</c>: current revision (a consistency token).</summary>
    public static RouteHandlerBuilder MapRevision(this RouteGroupBuilder group) =>
        group.MapGet("/revision", async (IRevisionWriterPersistence revisions, CancellationToken ct) => Results.Ok(new WriteResultContracts(await revisions.CurrentAsync(ct))))
            .WithSummary("Current revision of the tenant's configuration in this service");
}
