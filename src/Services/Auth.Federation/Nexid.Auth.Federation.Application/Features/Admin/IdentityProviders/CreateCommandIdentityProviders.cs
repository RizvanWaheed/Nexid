using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>POST <c>/api/admin/identity-providers</c>: Create identity provider.</summary>
public sealed record CreateCommandIdentityProviders(ProviderInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
