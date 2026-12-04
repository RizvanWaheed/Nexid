using Nexid.Common.Cqrs;

namespace Nexid.AppRegistry.Application.Features.Admin.Apps;

/// <summary>DELETE <c>/api/admin/apps/{id:guid}</c>: Delete application.</summary>
public sealed record DeleteCommandApps(Guid Id) : ICommandCqrs<OutcomeCqrs>;
