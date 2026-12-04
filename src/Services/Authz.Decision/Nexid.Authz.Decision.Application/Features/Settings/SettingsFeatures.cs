using Microsoft.EntityFrameworkCore;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Features.Bindings;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Features.Settings;

/// <summary>GET <c>/v1/decision/settings</c>.</summary>
public sealed record GetDecisionSettingsQuerySettings : IQueryCqrs<DecisionSettingsViewContracts>;

/// <summary>PUT <c>/v1/decision/settings</c>: default engines and algorithm, decision log, cache.</summary>
public sealed record UpdateDecisionSettingsCommandSettings(DecisionSettingsInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

public sealed class GetDecisionSettingsQueryHandlerSettings(IDecisionDbContextAbstractions db) : IQueryHandlerCqrs<GetDecisionSettingsQuerySettings, DecisionSettingsViewContracts>
{
    public async Task<DecisionSettingsViewContracts> HandleAsync(GetDecisionSettingsQuerySettings query, CancellationToken ct) =>
        DecisionSettingsViewContracts.From(await db.Settings.AsNoTracking().FirstOrDefaultAsync(ct) ?? DecisionSettings.Defaults());
}

public sealed class UpdateDecisionSettingsCommandHandlerSettings(IDecisionDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time)
    : ICommandHandlerCqrs<UpdateDecisionSettingsCommandSettings, OutcomeCqrs>
{
    public const int MaxCacheSeconds = 300;

    public async Task<OutcomeCqrs> HandleAsync(UpdateDecisionSettingsCommandSettings command, CancellationToken ct)
    {
        var i = command.Input;
        var engines = BindingValidationBindings.Engines(i.DefaultEngines, "defaultEngines");
        if (!Enum.IsDefined(i.DefaultAlgorithm)) throw new DomainValidationExceptionDomain("Unknown combining algorithm.");
        if (!Enum.IsDefined(i.Logging)) throw new DomainValidationExceptionDomain("logging must be off, denies or all.");
        if (i.CacheSeconds is < 0 or > MaxCacheSeconds) throw new DomainValidationExceptionDomain($"cacheSeconds must be 0–{MaxCacheSeconds}.");
        if (i.LogRetentionDays is < 1 or > 3650) throw new DomainValidationExceptionDomain("logRetentionDays must be 1–3650.");

        var (revision, _) = await writer.WriteAsync("settings.updated", async _ =>
        {
            var s = await db.Settings.FirstOrDefaultAsync(ct);
            if (s is null)
            {
                s = DecisionSettings.Defaults();
                db.Settings.Add(s);
            }
            s.DefaultEngines = [.. engines];
            s.DefaultAlgorithm = i.DefaultAlgorithm;
            s.Logging = i.Logging;
            s.CacheSeconds = i.CacheSeconds;
            s.LogRetentionDays = i.LogRetentionDays;
            s.UpdatedAt = time.GetUtcNow();
            return (true, $"Default {string.Join("+", engines)} ({i.DefaultAlgorithm}), log {i.Logging}, cache {i.CacheSeconds}s");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}
