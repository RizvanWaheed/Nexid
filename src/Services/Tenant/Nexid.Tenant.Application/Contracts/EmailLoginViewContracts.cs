using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Contracts;

/// <summary>Passwordless e-mail sign-in offered on the login page: a magic link, a one-time code, or both.</summary>
[WireName("EmailLoginView")]
public sealed record EmailLoginViewContracts(bool MagicLink, bool Code);
