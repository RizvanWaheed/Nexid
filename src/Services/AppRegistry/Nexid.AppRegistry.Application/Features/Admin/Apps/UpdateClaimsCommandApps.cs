using Nexid.AppRegistry.Domain;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}/claims</c>: Update claims of app.</summary>
public sealed record UpdateClaimsCommandApps(Guid Id, List<ClaimMapping> Mappings) : ICommandCqrs<OutcomeCqrs>;
