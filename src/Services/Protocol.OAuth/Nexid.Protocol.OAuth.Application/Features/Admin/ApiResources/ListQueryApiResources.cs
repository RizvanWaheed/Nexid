using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.ApiResources;

/// <summary>GET <c>/api/admin/api-resources</c>: List API resources (RFC 8707) of the organisation and of the installation.</summary>
public sealed record ListQueryApiResources() : IQueryCqrs<IReadOnlyList<ApiResourceViewContracts>>;
