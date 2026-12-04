using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Authz.Contracts;
using Nexid.Common.Cqrs;
using Nexid.Authz.Persistence;
using Nexid.Authz.Security;
using Nexid.Authz.Rebac.Application.Abstractions;
using Nexid.Authz.Rebac.Application.Contracts;
using Nexid.Authz.Rebac.Domain;
using Nexid.Authz.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Authz.Rebac.Application.Features.Schema;

/// <summary>PUT <c>/v1/rebac/schema</c>: Write a new schema version (rejected while live tuples would no longer fit it).</summary>
public sealed record WriteSchemaCommandSchema(SchemaInputContracts Input) : ICommandCqrs<OutcomeCqrs>;

/// <summary>GET <c>/v1/rebac/schema</c>: The schema in force.</summary>
public sealed record GetSchemaQuerySchema : IQueryCqrs<SchemaViewContracts?>;

/// <summary>GET <c>/v1/rebac/schema/versions</c>.</summary>
public sealed record ListSchemaVersionsQuerySchema : IQueryCqrs<IReadOnlyList<SchemaVersionViewContracts>>;

/// <summary>GET <c>/v1/rebac/schema/versions/{version}</c>.</summary>
public sealed record GetSchemaVersionQuerySchema(int Version) : IQueryCqrs<SchemaViewContracts?>;

/// <summary>POST <c>/v1/rebac/schema/validate</c>: Parse and check a schema, and list live tuples it would invalidate.</summary>
public sealed record ValidateSchemaQuerySchema(SchemaInputContracts Input) : IQueryCqrs<SchemaValidationContracts>;

internal static class SchemaSupportSchema
{
    public static IReadOnlyList<SchemaTypeViewContracts> Types(Domain.Schema schema) =>
        schema.Types.Values.OrderBy(t => t.Name, StringComparer.Ordinal)
            .Select(t => new SchemaTypeViewContracts(t.Name,
                t.Relations.Values.Select(r => $"{r.Name}: {string.Join(" | ", r.Allowed)}").ToList(),
                t.Permissions.Values.Select(p => $"{p.Name} = {p.Expression}").ToList()))
            .ToList();

    /// <summary>Live tuple shapes (type#relation@subjectType[#relation|:*]) that <paramref name="schema"/> would reject, with counts.</summary>
    public static async Task<IReadOnlyList<string>> IncompatibleAsync(IRebacDbContextAbstractions db, Domain.Schema schema, CancellationToken ct)
    {
        var shapes = await db.Tuples.AsNoTracking().Where(t => t.Live)
            .GroupBy(t => new { t.ObjectType, t.Relation, t.SubjectType, t.SubjectRelation, Wildcard = t.SubjectId == "*" })
            .Select(g => new { g.Key.ObjectType, g.Key.Relation, g.Key.SubjectType, g.Key.SubjectRelation, g.Key.Wildcard, Count = g.Count() })
            .ToListAsync(ct);
        var problems = new List<string>();
        foreach (var s in shapes)
        {
            var sample = new TupleKey(s.ObjectType, "x", s.Relation, s.SubjectType, s.Wildcard ? TupleKey.Wildcard : "x",
                s.SubjectRelation.Length == 0 ? null : s.SubjectRelation);
            if (TupleRules.Problem(schema, sample) is { } problem)
                problems.Add($"{s.Count} tuple(s) {s.ObjectType}#{s.Relation}@{(s.Wildcard ? s.SubjectType + ":*" : s.SubjectRelation.Length == 0 ? s.SubjectType : s.SubjectType + "#" + s.SubjectRelation)}: {problem}");
        }
        return problems;
    }

    public static Domain.Schema Parse(string text)
    {
        try { return SchemaParser.Parse(text); }
        catch (SchemaException ex)
        {
            throw new DomainValidationExceptionDomain(ex.Message, new Dictionary<string, string[]> { ["schema"] = [ex.Message] });
        }
    }
}

public sealed class WriteSchemaCommandHandlerSchema(IRebacDbContextAbstractions db, IRevisionWriterPersistence writer, ICallerSecurity caller, TimeProvider time)
    : ICommandHandlerCqrs<WriteSchemaCommandSchema, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(WriteSchemaCommandSchema command, CancellationToken ct)
    {
        var schema = SchemaSupportSchema.Parse(command.Input.Schema ?? "");
        var (revision, version) = await writer.WriteAsync("schema.written", async rev =>
        {
            var incompatible = await SchemaSupportSchema.IncompatibleAsync(db, schema, ct);
            if (incompatible.Count > 0)
                throw new ConflictExceptionDomain($"The schema does not fit existing relationships; delete them first: {string.Join("; ", incompatible.Take(20))}", "schema_incompatible");
            var current = await db.Schemas.OrderByDescending(s => s.Version).FirstOrDefaultAsync(ct);
            if (current?.Text == command.Input.Schema) return (current.Version, $"Schema unchanged (version {current.Version})");
            var next = (current?.Version ?? 0) + 1;
            db.Schemas.Add(new SchemaVersion { Version = next, Text = command.Input.Schema!, Revision = rev, CreatedBy = caller.Id, CreatedAt = time.GetUtcNow() });
            return (next, $"Schema version {next}: {schema.Types.Count} types");
        }, ct);
        return OutcomeCqrs.Ok(new { revision, version });
    }
}

public sealed class GetSchemaQueryHandlerSchema([FromKeyedServices(DataSourcesCqrs.Read)] IRebacDbContextAbstractions db) : IQueryHandlerCqrs<GetSchemaQuerySchema, SchemaViewContracts?>
{
    public async Task<SchemaViewContracts?> HandleAsync(GetSchemaQuerySchema query, CancellationToken ct) =>
        await db.Schemas.AsNoTracking().OrderByDescending(s => s.Version).FirstOrDefaultAsync(ct) is { } s ? GetSchemaVersionQueryHandlerSchema.View(s) : null;
}

public sealed class GetSchemaVersionQueryHandlerSchema([FromKeyedServices(DataSourcesCqrs.Read)] IRebacDbContextAbstractions db) : IQueryHandlerCqrs<GetSchemaVersionQuerySchema, SchemaViewContracts?>
{
    public async Task<SchemaViewContracts?> HandleAsync(GetSchemaVersionQuerySchema query, CancellationToken ct) =>
        await db.Schemas.AsNoTracking().SingleOrDefaultAsync(s => s.Version == query.Version, ct) is { } s ? View(s) : null;

    internal static SchemaViewContracts View(SchemaVersion s) =>
        new(s.Version, s.Text, s.Revision, s.CreatedBy, s.CreatedAt, SchemaSupportSchema.Types(SchemaParser.Parse(s.Text)));
}

public sealed class ListSchemaVersionsQueryHandlerSchema([FromKeyedServices(DataSourcesCqrs.Read)] IRebacDbContextAbstractions db)
    : IQueryHandlerCqrs<ListSchemaVersionsQuerySchema, IReadOnlyList<SchemaVersionViewContracts>>
{
    public async Task<IReadOnlyList<SchemaVersionViewContracts>> HandleAsync(ListSchemaVersionsQuerySchema query, CancellationToken ct) =>
        await db.Schemas.AsNoTracking().OrderByDescending(s => s.Version)
            .Select(s => new SchemaVersionViewContracts(s.Version, s.Revision, s.CreatedBy, s.CreatedAt)).ToListAsync(ct);
}

public sealed class ValidateSchemaQueryHandlerSchema(IRebacDbContextAbstractions db) : IQueryHandlerCqrs<ValidateSchemaQuerySchema, SchemaValidationContracts>
{
    public async Task<SchemaValidationContracts> HandleAsync(ValidateSchemaQuerySchema query, CancellationToken ct)
    {
        try
        {
            var schema = SchemaParser.Parse(query.Input.Schema ?? "");
            var incompatible = await SchemaSupportSchema.IncompatibleAsync(db, schema, ct);
            return new SchemaValidationContracts(incompatible.Count == 0, incompatible.Count == 0 ? null : "Existing relationships do not fit this schema.",
                null, null, SchemaSupportSchema.Types(schema), incompatible);
        }
        catch (SchemaException ex)
        {
            return new SchemaValidationContracts(false, ex.Message, ex.Line > 0 ? ex.Line : null, ex.Column > 0 ? ex.Column : null, null, null);
        }
    }
}
