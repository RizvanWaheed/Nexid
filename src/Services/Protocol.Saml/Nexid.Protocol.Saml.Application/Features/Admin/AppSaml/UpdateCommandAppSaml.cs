using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>PUT <c>/api/admin/apps/{appId:guid}/saml</c>: Update SAML of app.</summary>
public sealed record UpdateCommandAppSaml(Guid AppId, ServiceProviderInputContracts Input) : ICommandCqrs<ServiceProviderViewContracts>;
