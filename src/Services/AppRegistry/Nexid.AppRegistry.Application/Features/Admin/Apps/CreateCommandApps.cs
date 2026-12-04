using Nexid.AppRegistry.Application.Contracts;
using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>POST <c>/api/admin/apps</c>: Register application.</summary>
public sealed record CreateCommandApps(AppInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
