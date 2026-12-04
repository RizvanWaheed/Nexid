using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>DELETE <c>/api/admin/saml/identity-providers/{id:guid}</c>: Delete identity provider.</summary>
public sealed record DeleteCommandSamlIdentityProviders(Guid Id) : ICommandCqrs<OutcomeCqrs>;
