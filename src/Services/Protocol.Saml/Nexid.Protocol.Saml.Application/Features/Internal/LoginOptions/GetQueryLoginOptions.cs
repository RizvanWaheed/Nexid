using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: List login options.</summary>
public sealed record GetQueryLoginOptions : IQueryCqrs<IReadOnlyList<LoginOptionViewContracts>>;
