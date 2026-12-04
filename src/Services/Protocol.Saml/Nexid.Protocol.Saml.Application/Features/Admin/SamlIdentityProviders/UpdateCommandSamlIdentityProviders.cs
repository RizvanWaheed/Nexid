using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>PUT <c>/api/admin/saml/identity-providers/{id:guid}</c>: Update identity provider.</summary>
public sealed record UpdateCommandSamlIdentityProviders(Guid Id, IdentityProviderInputContracts Input) : ICommandCqrs<IdentityProviderViewContracts>;
