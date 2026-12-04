using Microsoft.Extensions.Options;
using Nexid.Common.Cqrs;
using Nexid.Protocol.Saml.Application.Contracts;

namespace Nexid.Protocol.Saml.Application.Features.Admin.AppSaml;

/// <summary>POST <c>/api/admin/apps/{appId:guid}/saml/metadata</c>: Import SP metadata.</summary>
public sealed record ImportMetadataCommandAppSaml(MetadataImportInputContracts Input) : ICommandCqrs<ServiceProviderInputContracts>;
