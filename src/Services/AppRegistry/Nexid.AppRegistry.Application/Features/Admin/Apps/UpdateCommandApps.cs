using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>PUT <c>/api/admin/apps/{id:guid}</c>: Update app.</summary>
public sealed record UpdateCommandApps(Guid Id, AppDetailsInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
