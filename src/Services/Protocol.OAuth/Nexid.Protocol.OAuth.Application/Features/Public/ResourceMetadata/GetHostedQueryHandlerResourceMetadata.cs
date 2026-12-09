using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

/// <summary>Handles <see cref="GetHostedQueryResourceMetadata"/> (GET <c>/api/oauth/protected-resources/{organisation}</c>).</summary>
public sealed class GetHostedQueryHandlerResourceMetadata(ProtectedResourceMetadataService metadata)
    : IQueryHandlerCqrs<GetHostedQueryResourceMetadata, IReadOnlyDictionary<string, object>?>
{
    public Task<IReadOnlyDictionary<string, object>?> HandleAsync(GetHostedQueryResourceMetadata query, CancellationToken ct) =>
        metadata.HostedAsync(query.Organisation, query.Resource, ct);
}
