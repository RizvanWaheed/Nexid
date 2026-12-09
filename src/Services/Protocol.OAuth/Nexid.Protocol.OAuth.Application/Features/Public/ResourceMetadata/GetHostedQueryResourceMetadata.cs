using Nexid.Common.Cqrs;

namespace Nexid.Protocol.OAuth.Application.Features.Public.ResourceMetadata;

/// <summary>GET <c>/api/oauth/protected-resources/{organisation}?resource=…</c>: hosted RFC 9728 metadata of an organisation's API resource.</summary>
public sealed record GetHostedQueryResourceMetadata(string Organisation, string? Resource) : IQueryCqrs<IReadOnlyDictionary<string, object>?>;
