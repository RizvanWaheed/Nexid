using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Account.Catalog;

/// <summary>GET <c>/api/account/catalog</c>: List requestable groups and roles.</summary>
public sealed record ListQueryCatalog : IQueryCqrs<object>;
