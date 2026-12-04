using Nexid.Common.Cqrs;
using Nexid.Auth.Tenancy;
using Nexid.Protocol.Saml.Application.Contracts;
using Nexid.Protocol.Saml.Application.Services;

namespace Nexid.Protocol.Saml.Application.Features.Public.SamlSp;

/// <summary>POST <c>/saml/{tenant}/sp/acs</c>: Validate the identity provider's response and sign the user in.</summary>
public sealed record AssertionConsumerServiceCommandSamlSp(TenantInfoTenancy Tenant, SamlUrlsContracts Urls, SamlEnvelopeContracts Envelope, SpChallengeStateContracts State) : ICommandCqrs<FederationOutcomeContracts>;
