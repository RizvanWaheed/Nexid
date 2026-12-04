using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;

namespace Nexid.Protocol.Saml.Application.Features.Admin.SamlSettings;

/// <summary>POST <c>/api/admin/saml/signing-key/rotate</c>: Rotate the tenant SAML signing key.</summary>
public sealed record RotateSigningKeyCommandSamlSettings : ICommandCqrs<OutcomeCqrs>;
