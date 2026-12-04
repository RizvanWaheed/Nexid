using System.Text.Json;
using Nexid.Common.Cqrs;
using Nexid.Tenant.Application.Contracts;

namespace Nexid.Tenant.Application.Features.Public.AuthContext;

/// <summary>GET <c>/api/auth/context</c>: Get context.</summary>
public sealed record GetQueryAuthContext(string? ReturnUrl) : IQueryCqrs<AuthContextResponseContracts>;
