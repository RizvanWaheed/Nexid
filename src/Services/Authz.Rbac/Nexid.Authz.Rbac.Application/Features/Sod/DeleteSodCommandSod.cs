using Nexid.Common.Cqrs;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

/// <summary>DELETE <c>/v1/rbac/sod/{id}</c>.</summary>
public sealed record DeleteSodCommandSod(Guid Id) : ICommandCqrs<OutcomeCqrs>;
