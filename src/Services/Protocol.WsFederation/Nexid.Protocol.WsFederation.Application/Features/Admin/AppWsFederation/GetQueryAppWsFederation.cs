using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/wsfed</c>: Get WS-Federation settings.</summary>
public sealed record GetQueryAppWsFederation(Guid AppId) : IQueryCqrs<OutcomeCqrs>;
