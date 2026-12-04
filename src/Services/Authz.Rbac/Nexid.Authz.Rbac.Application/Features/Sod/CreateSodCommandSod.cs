using Nexid.Common.Cqrs;
using Nexid.Authz.Rbac.Application.Contracts;

namespace Nexid.Authz.Rbac.Application.Features.Sod;

/// <summary>POST <c>/v1/rbac/sod</c>: Create a static separation-of-duty constraint.</summary>
public sealed record CreateSodCommandSod(SodInputContracts Input) : ICommandCqrs<OutcomeCqrs>;
