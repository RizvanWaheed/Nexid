using Nexid.Common.Cqrs;

namespace Nexid.Directory.Application.Features.Internal.Catalog;

/// <summary>GET <c>/internal/catalog/{kind}/{id:guid}</c>: Resolve a catalog item.</summary>
public sealed record GetItemQueryCatalog(string Kind, Guid Id) : IQueryCqrs<OutcomeCqrs>;
