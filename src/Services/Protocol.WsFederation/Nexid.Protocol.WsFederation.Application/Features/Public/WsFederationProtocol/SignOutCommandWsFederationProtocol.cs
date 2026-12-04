using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.WsFederation.Application.Contracts;
using Nexid.Protocol.WsFederation.Application.Services;

namespace Nexid.Protocol.WsFederation.Application.Features.Public.WsFederationProtocol;

/// <summary>wa=wsignout1.0 on <c>/wsfed/{tenant}</c>: End the session and plan the relying-party clean-up page.</summary>
public sealed record SignOutCommandWsFederationProtocol(Guid? SessionId, string? Realm, string? Reply, string Fallback) : ICommandCqrs<WsFedSignOutPlanContracts>;
