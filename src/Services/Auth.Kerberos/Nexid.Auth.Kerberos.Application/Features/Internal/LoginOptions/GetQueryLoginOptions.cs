using System.Text.Encodings.Web;
using Nexid.Auth.Kerberos.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Kerberos.Application.Features.Internal.LoginOptions;

/// <summary>GET <c>/internal/login-options</c>: List login options.</summary>
public sealed record GetQueryLoginOptions : IQueryCqrs<KerberosLoginOptionsContracts>;
