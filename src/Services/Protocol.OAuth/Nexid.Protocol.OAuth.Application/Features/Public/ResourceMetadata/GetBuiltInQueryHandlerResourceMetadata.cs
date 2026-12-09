using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

/// <summary>Handles <see cref="GetBuiltInQueryResourceMetadata"/> (GET <c>/.well-known/oauth-protected-resource/{**path}</c>).</summary>
public sealed class GetBuiltInQueryHandlerResourceMetadata(ProtectedResourceMetadataService metadata)
    : IQueryHandlerCqrs<GetBuiltInQueryResourceMetadata, IReadOnlyDictionary<string, object>?>
{
    public Task<IReadOnlyDictionary<string, object>?> HandleAsync(GetBuiltInQueryResourceMetadata query, CancellationToken ct) =>
        Task.FromResult(metadata.BuiltIn(query.Path));
}
