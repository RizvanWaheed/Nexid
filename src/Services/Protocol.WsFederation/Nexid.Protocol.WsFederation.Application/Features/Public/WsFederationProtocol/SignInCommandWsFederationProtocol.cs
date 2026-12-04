using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>wa=wsignin1.0 on <c>/wsfed/{tenant}</c>: Issue a token for the relying party, or ask for (re-)authentication.</summary>
public sealed record SignInCommandWsFederationProtocol(TenantInfoTenancy Tenant, WsFedUrlsContracts Urls, WsFedSignInRequestContracts Request, WsFedSessionContracts? Session, DateTimeOffset ReceivedAt) : ICommandCqrs<WsFedOutcomeContracts>;
