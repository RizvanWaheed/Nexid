using Nexid.Auth.Federation.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.Auth.Federation.Application.Features.Admin.IdentityProviders;

/// <summary>PUT <c>/api/admin/identity-providers/{id:guid}</c>: Update identity provider.</summary>
public sealed record UpdateCommandIdentityProviders(Guid Id, ProviderInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
