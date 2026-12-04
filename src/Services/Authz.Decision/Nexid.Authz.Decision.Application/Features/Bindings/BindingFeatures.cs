using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Decision.Application.Abstractions;
using Nexid.Authz.Decision.Application.Contracts;
using Nexid.Authz.Decision.Application.Services;
using Nexid.Authz.Decision.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Decision.Application.Features.Bindings;

/// <summary>POST <c>/v1/decision/bindings</c>.</summary>
public sealed record CreateBindingCommandBindings(BindingInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>PUT <c>/v1/decision/bindings/{id}</c> (optimistic: pass <c>version</c>).</summary>
public sealed record UpdateBindingCommandBindings(Guid Id, BindingInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/decision/bindings/{id}</c>.</summary>
public sealed record DeleteBindingCommandBindings(Guid Id) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/decision/bindings/{id}</c>.</summary>
public sealed record GetBindingQueryBindings(Guid Id) : IQueryCqrs<BindingViewContracts?>;

/// <summary>GET <c>/v1/decision/bindings</c>.</summary>
public sealed record ListBindingsQueryBindings : IQueryCqrs<IReadOnlyList<BindingViewContracts>>;

/// <summary>GET <c>/v1/decision/bindings/resolve?resourceType=&amp;action=</c>: the binding a request would use.</summary>
public sealed record ResolveBindingQueryBindings(string ResourceType, string Action) : IQueryCqrs<ResolvedBindingViewContracts>;

internal static class BindingValidationBindings
{
    public static IReadOnlyList<string> Engines(IReadOnlyList<string>? engines, string field)
    {
        var list = (engines ?? []).Select(e => e?.Trim().ToLowerInvariant() ?? "").ToList();
        if (list.Count == 0) throw new DomainValidationExceptionDomain($"{field} must name at least one engine.");
        var unknown = list.Where(e => !ServiceNames.Engines.Contains(e)).ToList();
        if (unknown.Count > 0) throw new DomainValidationExceptionDomain($"Unknown engine(s): {string.Join(", ", unknown)}. Use {string.Join(", ", ServiceNames.Engines)}.");
        if (list.Distinct().Count() != list.Count) throw new DomainValidationExceptionDomain($"{field} lists an engine twice.");
        return list;
    }

    public static (string Name, string Type, string Action, IReadOnlyList<string> Engines) Validate(BindingInputContracts i)
    {
        var name = i.Name?.Trim() ?? "";
        if (!Identifiers.IsType(name) || name == BindingResolver.DefaultName || name == "resolve")
            throw new DomainValidationExceptionDomain("name must be lowercase letters, digits and _ (starting with a letter), other than 'default' and 'resolve'.");
        var type = string.IsNullOrWhiteSpace(i.ResourceType) ? EngineBinding.Any : i.ResourceType.Trim();
        var action = string.IsNullOrWhiteSpace(i.Action) ? EngineBinding.Any : i.Action.Trim();
        if (type != EngineBinding.Any && !Identifiers.IsType(type)) throw new DomainValidationExceptionDomain("resourceType must be a type name or *.");
        if (action != EngineBinding.Any && !Identifiers.IsAction(action)) throw new DomainValidationExceptionDomain("action must be an action name or *.");
        if (type == EngineBinding.Any && action == EngineBinding.Any)
            throw new DomainValidationExceptionDomain("A binding for every type and action is the default: change it with PUT /v1/decision/settings.");
        if (!Enum.IsDefined(i.Algorithm)) throw new DomainValidationExceptionDomain("Unknown combining algorithm.");
        if (i.Description is { Length: > 2000 }) throw new DomainValidationExceptionDomain("description is longer than 2000 characters.");
        return (name, type, action, Engines(i.Engines, "engines"));
    }

    /// <summary>A binding may only name models enabled in the tenant's access profile.</summary>
    public static async Task EnsureEnabledAsync(IDecisionDbContextAbstractions db, IReadOnlyList<string> engines, CancellationToken ct)
    {
        var profile = await db.Profiles.AsNoTracking().FirstOrDefaultAsync(ct) ?? AccessProfile.Defaults();
        var off = engines.Where(e => !profile.Enabled(e)).ToList();
        if (off.Count > 0)
            throw new DomainValidationExceptionDomain($"Model(s) {string.Join(", ", off)} are not enabled for this tenant (PUT /v1/decision/profile).");
    }

    public static async Task EnsureUniqueAsync(IDecisionDbContextAbstractions db, Guid? self, string name, string type, string action, CancellationToken ct)
    {
        if (await db.Bindings.AnyAsync(b => b.Id != self && b.Name == name, ct))
            throw new ConflictExceptionDomain($"A binding named '{name}' exists.", "binding_exists");
        if (await db.Bindings.AnyAsync(b => b.Id != self && b.ResourceType == type && b.Action == action, ct))
            throw new ConflictExceptionDomain($"Another binding already covers {type} / {action}.", "binding_overlap");
    }
}

public sealed class CreateBindingCommandHandlerBindings(IDecisionDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<CreateBindingCommandBindings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(CreateBindingCommandBindings command, CancellationToken ct)
    {
        var (name, type, action, engines) = BindingValidationBindings.Validate(command.Input);
        var now = time.GetUtcNow();
        var binding = new EngineBinding
        {
            Name = name, ResourceType = type, Action = action, Engines = [.. engines], Algorithm = command.Input.Algorithm,
            Description = command.Input.Description, CreatedAt = now, UpdatedAt = now,
        };
        await writer.WriteAsync("binding.created", async _ =>
        {
            await BindingValidationBindings.EnsureEnabledAsync(db, engines, ct);
            await BindingValidationBindings.EnsureUniqueAsync(db, null, name, type, action, ct);
            db.Bindings.Add(binding);
            return (true, $"Binding {name}: {type}/{action} → {string.Join("+", engines)} ({command.Input.Algorithm})");
        }, ct);
        return OutcomeCqrs.Created($"/v1/decision/bindings/{binding.Id}", BindingViewContracts.From(binding));
    }
}

public sealed class UpdateBindingCommandHandlerBindings(IDecisionDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<UpdateBindingCommandBindings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(UpdateBindingCommandBindings command, CancellationToken ct)
    {
        var (name, type, action, engines) = BindingValidationBindings.Validate(command.Input);
        var (_, view) = await writer.WriteAsync("binding.updated", async _ =>
        {
            var binding = await db.Bindings.FirstOrDefaultAsync(b => b.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain($"Binding {command.Id}");
            if (command.Input.Version is int v && v != binding.Version)
                throw new ConflictExceptionDomain($"The binding changed (version {binding.Version}); reload it.", "version_conflict");
            await BindingValidationBindings.EnsureEnabledAsync(db, engines, ct);
            await BindingValidationBindings.EnsureUniqueAsync(db, binding.Id, name, type, action, ct);
            binding.Name = name;
            binding.ResourceType = type;
            binding.Action = action;
            binding.Engines = [.. engines];
            binding.Algorithm = command.Input.Algorithm;
            binding.Description = command.Input.Description;
            binding.Version++;
            binding.UpdatedAt = time.GetUtcNow();
            return (BindingViewContracts.From(binding), $"Binding {name}: {type}/{action} → {string.Join("+", engines)} ({command.Input.Algorithm})");
        }, ct);
        return OutcomeCqrs.Ok(view);
    }
}

public sealed class DeleteBindingCommandHandlerBindings(IDecisionDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteBindingCommandBindings, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteBindingCommandBindings command, CancellationToken ct)
    {
        await writer.WriteAsync("binding.deleted", async _ =>
        {
            var binding = await db.Bindings.FirstOrDefaultAsync(b => b.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain($"Binding {command.Id}");
            db.Bindings.Remove(binding);
            return (true, $"Binding {binding.Name} deleted");
        }, ct);
        return OutcomeCqrs.NoContent();
    }
}

public sealed class GetBindingQueryHandlerBindings([FromKeyedServices(DataSourcesCqrs.Read)] IDecisionDbContextAbstractions db) : IQueryHandlerCqrs<GetBindingQueryBindings, BindingViewContracts?>
{
    public async Task<BindingViewContracts?> HandleAsync(GetBindingQueryBindings query, CancellationToken ct) =>
        await db.Bindings.AsNoTracking().FirstOrDefaultAsync(b => b.Id == query.Id, ct) is { } b ? BindingViewContracts.From(b) : null;
}

public sealed class ListBindingsQueryHandlerBindings([FromKeyedServices(DataSourcesCqrs.Read)] IDecisionDbContextAbstractions db) : IQueryHandlerCqrs<ListBindingsQueryBindings, IReadOnlyList<BindingViewContracts>>
{
    public async Task<IReadOnlyList<BindingViewContracts>> HandleAsync(ListBindingsQueryBindings query, CancellationToken ct) =>
        (await db.Bindings.AsNoTracking().OrderBy(b => b.ResourceType).ThenBy(b => b.Action).ToListAsync(ct)).Select(BindingViewContracts.From).ToList();
}

public sealed class ResolveBindingQueryHandlerBindings(DecisionSnapshotsServices snapshots) : IQueryHandlerCqrs<ResolveBindingQueryBindings, ResolvedBindingViewContracts>
{
    public async Task<ResolvedBindingViewContracts> HandleAsync(ResolveBindingQueryBindings query, CancellationToken ct)
    {
        var (config, _) = await snapshots.ConfigAsync(new ConsistencyContracts(ConsistencyContracts.FullyConsistent), ct);
        var r = BindingResolver.Resolve(config.Bindings, config.Settings, query.ResourceType, query.Action);
        return new ResolvedBindingViewContracts(r.Name, r.Engines, r.Algorithm);
    }
}
