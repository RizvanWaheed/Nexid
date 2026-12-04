using System.Text.RegularExpressions;
using Nexid.Common.Cqrs;
using Nexid.Auth.SharedKernel;
using Nexid.Tenant.Application.Features.Common;
using Nexid.Common.SharedKernel;

namespace Nexid.Tenant.Application.Features.Admin.TenantSettings;

/// <summary>Handles <see cref="UpdateNameCommandTenantSettings"/> (PUT <c>/api/admin/tenant/name</c>: Rename tenant).</summary>
public sealed class UpdateNameCommandHandlerTenantSettings(MutationContextCommon m) : ICommandHandlerCqrs<UpdateNameCommandTenantSettings, OutcomeCqrs>
{
    public Task<OutcomeCqrs> HandleAsync(UpdateNameCommandTenantSettings command, CancellationToken ct)
    {
        var input = command.Input;
        return m.ApplyAsync("admin.tenant.renamed", t =>
        {
            if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Trim().Length > 256) throw new DomainValidationExceptionDomain("Name is required (max 256).");
            t.Name = input.Name.Trim();
        }, ct);
    }
}
