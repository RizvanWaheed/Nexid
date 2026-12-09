using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Internal.MetadataDocuments;

/// <summary>POST <c>/internal/oauth/client-metadata-documents</c>: Register or refresh a client from its metadata document.</summary>
public sealed record EnsureCommandMetadataDocuments(MetadataDocumentClientContracts Request) : ICommandCqrs<MetadataDocumentResultContracts>;
