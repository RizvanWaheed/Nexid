using Nexid.Common.Cqrs;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

/// <summary>GET <c>/.well-known/oauth-protected-resource/{**path}</c>: RFC 9728 metadata of one of Nexid's own APIs.</summary>
public sealed record GetBuiltInQueryResourceMetadata(string? Path) : IQueryCqrs<IReadOnlyDictionary<string, object>?>;
