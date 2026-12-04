using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Settings;

/// <summary>GET <c>/v1/abac/settings</c>.</summary>
public sealed record GetSettingsQuerySettings : IQueryCqrs<SettingsViewContracts>;

/// <summary>PUT <c>/v1/abac/settings</c>: How the effects of applicable policies combine.</summary>
public sealed record UpdateSettingsCommandSettings(SettingsInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

public sealed class GetSettingsQueryHandlerSettings(IAbacDbContextAbstractions db) : IQueryHandlerCqrs<GetSettingsQuerySettings, SettingsViewContracts>
{
    public async Task<SettingsViewContracts> HandleAsync(GetSettingsQuerySettings query, CancellationToken ct) =>
        await db.Settings.AsNoTracking().FirstOrDefaultAsync(ct) is { } s
            ? new SettingsViewContracts(s.PolicyAlgorithm, s.UpdatedAt)
            : new SettingsViewContracts(CombiningAlgorithm.DenyOverrides, null);
}

public sealed class UpdateSettingsCommandHandlerSettings(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<UpdateSettingsCommandSettings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateSettingsCommandSettings command, CancellationToken ct)
    {
        if (!Enum.IsDefined(command.Input.PolicyAlgorithm)) throw new DomainValidationExceptionDomain("Unknown combining algorithm.");
        var (revision, _) = await writer.WriteAsync("settings.updated", async _ =>
        {
            var settings = await db.Settings.FirstOrDefaultAsync(ct);
            if (settings is null)
            {
                settings = new AbacSettings();
                db.Settings.Add(settings);
            }
            settings.PolicyAlgorithm = command.Input.PolicyAlgorithm;
            settings.UpdatedAt = time.GetUtcNow();
            return (true, $"Policy combining algorithm set to {command.Input.PolicyAlgorithm}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
