using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.WsFederation.Application.Contracts;

namespace Nexid.Protocol.WsFederation.Application.Features.Admin.AppWsFederation;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/wsfed</c>: Update WS-Fed of app.</summary>
public sealed record UpdateCommandAppWsFederation(Guid AppId, RelyingPartyInputContracts Input) : ICommandCqrs<RelyingPartyViewContracts>;
