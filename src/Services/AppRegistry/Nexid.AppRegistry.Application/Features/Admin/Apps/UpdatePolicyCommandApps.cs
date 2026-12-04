using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}/policy</c>: Update policy of app.</summary>
public sealed record UpdatePolicyCommandApps(Guid Id, PolicyInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
