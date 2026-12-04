using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Abac.Application.Abstractions;
using Nexid.Authz.Abac.Application.Contracts;
using Nexid.Authz.Abac.Domain;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Abac.Application.Features.Attributes;

/// <summary>POST <c>/v1/abac/attributes/definitions</c>: Document an attribute policies may use.</summary>
public sealed record DefineAttributeCommandAttributes(AttributeDefinitionInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/abac/attributes/definitions/{id}</c>.</summary>
public sealed record DeleteAttributeDefinitionCommandAttributes(Guid Id) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/abac/attributes/definitions</c>: The catalogue, with the policies that use each attribute and undeclared attributes in use.</summary>
public sealed record ListAttributeDefinitionsQueryAttributes : IQueryCqrs<IReadOnlyList<AttributeDefinitionViewContracts>>;

/// <summary>PUT <c>/v1/abac/attributes/{key}</c>: Store the attributes of a subject or resource (<c>user:7c1e…</c>, <c>document:q3</c>).</summary>
public sealed record PutAttributesCommandAttributes(string Key, AttributeRecordInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>DELETE <c>/v1/abac/attributes/{key}</c>.</summary>
public sealed record DeleteAttributesCommandAttributes(string Key) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/abac/attributes/{key}</c>.</summary>
public sealed record GetAttributesQueryAttributes(string Key) : IQueryCqrs<AttributeRecordViewContracts?>;

/// <summary>GET <c>/v1/abac/attributes?prefix=&amp;cursor=&amp;limit=</c>: Stored records whose key starts with a prefix (e.g. <c>document:</c>).</summary>
public sealed record ListAttributesQueryAttributes(string? Prefix, string? Cursor, int Limit) : IQueryCqrs<PageContracts<AttributeRecordViewContracts>>;

internal static class AttributeKeysAttributes
{
    public static string Validate(string key) =>
        SubjectKey.TryParse(key, out var k) ? k.ToString() : throw new DomainValidationExceptionDomain("The key must be type:id, e.g. user:7c1e… or document:q3-report.");

    public const int MaxJsonLength = 64 * 1024;
}

public sealed class DefineAttributeCommandHandlerAttributes(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer, TimeProvider time) : ICommandHandlerCqrs<DefineAttributeCommandAttributes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DefineAttributeCommandAttributes command, CancellationToken ct)
    {
        var input = command.Input;
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 200 || !input.Name.Split('.').All(s => s.Length > 0 && s.All(c => char.IsLetterOrDigit(c) || c == '_')))
            throw new DomainValidationExceptionDomain("name must be a dotted path of identifiers, e.g. department or address.country.");
        Guid id = default;
        var (revision, _) = await writer.WriteAsync("attribute.defined", async _ =>
        {
            if (await db.AttributeDefinitions.AnyAsync(d => d.Category == input.Category && d.Name == input.Name, ct))
                throw new ConflictExceptionDomain("The attribute is already defined.");
            var d = new AttributeDefinition
            {
                Category = input.Category, Name = input.Name, Type = input.Type, Description = input.Description?.Trim(), Source = input.Source?.Trim(),
                CreatedAt = time.GetUtcNow(),
            };
            db.AttributeDefinitions.Add(d);
            id = d.Id;
            return (true, $"Defined attribute {d.Path} ({d.Type})");
        }, ct);
        return OutcomeCqrs.Created($"/v1/abac/attributes/definitions/{id}", new { id, revision });
    }
}

public sealed class DeleteAttributeDefinitionCommandHandlerAttributes(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteAttributeDefinitionCommandAttributes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteAttributeDefinitionCommandAttributes command, CancellationToken ct)
    {
        var (revision, _) = await writer.WriteAsync("attribute.undefined", async _ =>
        {
            var d = await db.AttributeDefinitions.SingleOrDefaultAsync(x => x.Id == command.Id, ct) ?? throw new NotFoundExceptionDomain("Attribute definition");
            db.AttributeDefinitions.Remove(d);
            return (true, $"Removed attribute definition {d.Path}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}

public sealed class ListAttributeDefinitionsQueryHandlerAttributes([FromKeyedServices(DataSourcesCqrs.Read)] IAbacDbContextAbstractions db)
    : IQueryHandlerCqrs<ListAttributeDefinitionsQueryAttributes, IReadOnlyList<AttributeDefinitionViewContracts>>
{
    public async Task<IReadOnlyList<AttributeDefinitionViewContracts>> HandleAsync(ListAttributeDefinitionsQueryAttributes query, CancellationToken ct)
    {
        var definitions = await db.AttributeDefinitions.AsNoTracking().OrderBy(d => d.Category).ThenBy(d => d.Name).ToListAsync(ct);
        var compiled = new List<CompiledPolicy>();
        foreach (var p in await db.Policies.AsNoTracking().ToListAsync(ct))
        {
            try { compiled.Add(new CompiledPolicy(p)); }
            catch (Expressions.ExpressionException) { /* listed by the policy API */ }
        }
        var result = definitions.Select(d => new AttributeDefinitionViewContracts(d.Id, d.Path, d.Category, d.Name, d.Type, d.Description, d.Source,
            compiled.Where(p => p.Reads(d.Path)).Select(p => p.Policy.Name).ToList())).ToList();

        // Attributes read by policies but not declared: shown with an empty id so administrators can document them.
        string[] builtIn = ["subject.type", "subject.id", "subject.groups", "subject.roles", "resource.type", "resource.id", "resource.scope", "action.name", "env.now", "env.revision"];
        var declared = definitions.Select(d => d.Path).ToHashSet(StringComparer.Ordinal);
        var undeclared = compiled.SelectMany(p => p.References.Where(r => r.Contains('.')).Select(r => (Path: r, Policy: p.Policy.Name)))
            .Where(x => !declared.Contains(x.Path) && !builtIn.Contains(x.Path) && !declared.Any(d => x.Path.StartsWith(d + ".", StringComparison.Ordinal)))
            .GroupBy(x => x.Path);
        foreach (var u in undeclared)
        {
            var category = Enum.TryParse<AttributeCategory>(u.Key.Split('.')[0], true, out var c) ? c : AttributeCategory.Context;
            result.Add(new AttributeDefinitionViewContracts(Guid.Empty, u.Key, category, u.Key[(u.Key.IndexOf('.') + 1)..], AttributeType.String,
                "Used by a policy but not declared.", null, u.Select(x => x.Policy).Distinct().ToList()));
        }
        return result;
    }
}

public sealed class PutAttributesCommandHandlerAttributes(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time) : ICommandHandlerCqrs<PutAttributesCommandAttributes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(PutAttributesCommandAttributes command, CancellationToken ct)
    {
        var key = AttributeKeysAttributes.Validate(command.Key);
        var json = JsonSerializer.Serialize(command.Input.Attributes ?? []);
        if (json.Length > AttributeKeysAttributes.MaxJsonLength) throw new DomainValidationExceptionDomain($"Attributes are limited to {AttributeKeysAttributes.MaxJsonLength / 1024} KB per key.");
        string[] reserved = ["type", "id", "scope", "groups", "roles"];
        var clash = (command.Input.Attributes ?? []).Keys.Intersect(reserved).ToList();
        if (clash.Count > 0) throw new DomainValidationExceptionDomain($"Reserved attribute names: {string.Join(", ", clash)} (they are computed).");
        var (revision, _) = await writer.WriteAsync("attributes.put", async _ =>
        {
            var record = await db.AttributeRecords.SingleOrDefaultAsync(r => r.Key == key, ct);
            if (record is null) db.AttributeRecords.Add(record = new AttributeRecord { Key = key, AttributesJson = json, UpdatedBy = caller.Id });
            record.AttributesJson = json;
            record.UpdatedAt = time.GetUtcNow();
            record.UpdatedBy = caller.Id;
            return (true, $"Stored {command.Input.Attributes?.Count ?? 0} attributes of {key}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}

public sealed class DeleteAttributesCommandHandlerAttributes(IAbacDbContextAbstractions db, IRevisionWriterPersistence writer) : ICommandHandlerCqrs<DeleteAttributesCommandAttributes, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DeleteAttributesCommandAttributes command, CancellationToken ct)
    {
        var key = AttributeKeysAttributes.Validate(command.Key);
        var (revision, _) = await writer.WriteAsync("attributes.deleted", async _ =>
        {
            var record = await db.AttributeRecords.SingleOrDefaultAsync(r => r.Key == key, ct) ?? throw new NotFoundExceptionDomain($"Attributes of {key}");
            db.AttributeRecords.Remove(record);
            return (true, $"Deleted attributes of {key}");
        }, ct);
        return OutcomeCqrs.Ok(new WriteResultContracts(revision));
    }
}

public sealed class GetAttributesQueryHandlerAttributes([FromKeyedServices(DataSourcesCqrs.Read)] IAbacDbContextAbstractions db) : IQueryHandlerCqrs<GetAttributesQueryAttributes, AttributeRecordViewContracts?>
{
    public async Task<AttributeRecordViewContracts?> HandleAsync(GetAttributesQueryAttributes query, CancellationToken ct)
    {
        var key = AttributeKeysAttributes.Validate(query.Key);
        return await db.AttributeRecords.AsNoTracking().SingleOrDefaultAsync(r => r.Key == key, ct) is { } r ? ListAttributesQueryHandlerAttributes.View(r) : null;
    }
}

public sealed class ListAttributesQueryHandlerAttributes([FromKeyedServices(DataSourcesCqrs.Read)] IAbacDbContextAbstractions db) : IQueryHandlerCqrs<ListAttributesQueryAttributes, PageContracts<AttributeRecordViewContracts>>
{
    public async Task<PageContracts<AttributeRecordViewContracts>> HandleAsync(ListAttributesQueryAttributes query, CancellationToken ct)
    {
        var limit = Math.Clamp(query.Limit <= 0 ? 100 : query.Limit, 1, 500);
        var offset = OffsetCursorContracts.Decode(query.Cursor);
        var q = db.AttributeRecords.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(query.Prefix)) q = q.Where(r => r.Key.StartsWith(query.Prefix));
        var rows = await q.OrderBy(r => r.Key).Skip(offset).Take(limit + 1).ToListAsync(ct);
        var page = rows.Take(limit).Select(View).ToList();
        return new PageContracts<AttributeRecordViewContracts>(page, OffsetCursorContracts.Next(offset, page.Count, rows.Count > limit));
    }

    internal static AttributeRecordViewContracts View(AttributeRecord r) =>
        new(r.Key, JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(r.AttributesJson) ?? [], r.UpdatedAt, r.UpdatedBy);
}
