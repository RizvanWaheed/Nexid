using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>POST <c>/api/admin/saml/identity-providers</c>: Create identity provider.</summary>
public sealed record CreateCommandSamlIdentityProviders(IdentityProviderInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
