using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>GET <c>/api/admin/apps/{appId:guid}/saml</c>: Get SAML service provider settings.</summary>
public sealed record GetQueryAppSaml(Guid AppId) : IQueryCqrs<OutcomeCqrs>;
