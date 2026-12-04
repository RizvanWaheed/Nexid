using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlIdentityProviders;

/// <summary>POST <c>/api/admin/saml/identity-providers/metadata</c>: Import IdP metadata.</summary>
public sealed record ImportMetadataCommandSamlIdentityProviders(MetadataImportInputContracts Input) : ICommandCqrs<IdentityProviderInputContracts>;
