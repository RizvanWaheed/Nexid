using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;
using Nexid.Protocol.OAuth.Application.Services;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.MetadataDocuments;

/// <summary>Handles <see cref="EnsureCommandMetadataDocuments"/> (POST <c>/internal/oauth/client-metadata-documents</c>: Register or refresh a client from its metadata document).</summary>
public sealed class EnsureCommandHandlerMetadataDocuments(ClientRegistrationService registrations) : ICommandHandlerCqrs<EnsureCommandMetadataDocuments, MetadataDocumentResultContracts>
{
    public async Task<MetadataDocumentResultContracts> HandleAsync(EnsureCommandMetadataDocuments command, CancellationToken ct)
    {
        return await registrations.EnsureMetadataDocumentClientAsync(command.Request, ct);
    }
}
