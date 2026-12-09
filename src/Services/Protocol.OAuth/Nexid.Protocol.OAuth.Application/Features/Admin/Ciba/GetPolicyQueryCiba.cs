using Nexid.Common.Cqrs;
using Nexid.Protocol.OAuth.Application.Contracts;

namespace Nexid.Protocol.OAuth.Application.Features.Admin.Ciba;

/// <summary>GET <c>/api/admin/oauth/ciba</c>: Backchannel authentication (CIBA) rules of the organisation.</summary>
public sealed record GetPolicyQueryCiba() : IQueryCqrs<CibaPolicyViewContracts>;
