using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Common.Persistence;

/// <summary>Model-building helpers whose mapping depends on the engine (JSON documents, partial unique indexes).</summary>
public static class PortableModelBuilderExtensionsPersistence
{
    internal const string FunctionalIndexAnnotation = "Nexid:FunctionalUniqueIndexes";

    /// <summary>A single owned value stored as one JSON column: native JSON mapping where available, a JSON value converter otherwise.</summary>
    public static EntityTypeBuilder<TEntity> OwnsJson<TEntity, TOwned>(this EntityTypeBuilder<TEntity> entity,
        Expression<Func<TEntity, TOwned?>> navigation, ISqlDialectProviders dialect)
        where TEntity : class
        where TOwned : class
    {
        if (dialect.SupportsJsonColumns)
            entity.OwnsOne(navigation, o => o.ToJson());
        else
            entity.Property(navigation).HasConversion(new JsonValueConverterPersistence<TOwned?>(), new JsonValueComparerPersistence<TOwned?>());
        return entity;
    }

    /// <summary>A list of owned values stored as one JSON column.</summary>
    public static EntityTypeBuilder<TEntity> OwnsManyJson<TEntity, TOwned>(this EntityTypeBuilder<TEntity> entity,
        Expression<Func<TEntity, List<TOwned>>> navigation, ISqlDialectProviders dialect)
        where TEntity : class
        where TOwned : class
    {
        if (dialect.SupportsJsonColumns)
            entity.OwnsMany(Expression.Lambda<Func<TEntity, IEnumerable<TOwned>?>>(navigation.Body, navigation.Parameters), o => o.ToJson());
        else
            entity.Property(navigation).HasConversion(new JsonValueConverterPersistence<List<TOwned>>(), new JsonValueComparerPersistence<List<TOwned>>());
        return entity;
    }

    /// <summary>
    /// Unique index over <paramref name="properties"/> that only covers rows matching <paramref name="condition"/>
    /// (PostgreSQL/SQL Server filtered index; MySQL/Oracle functional unique index created after the tables, plus a plain
    /// index for lookups). Column names are the property names.
    /// </summary>
    public static EntityTypeBuilder<TEntity> HasUniqueIndexWhere<TEntity>(this EntityTypeBuilder<TEntity> entity, ISqlDialectProviders dialect,
        IndexConditionProviders condition, params string[] properties)
        where TEntity : class
    {
        if (dialect.SupportsFilteredIndexes)
        {
            entity.HasIndex(properties).IsUnique().HasFilter(dialect.IndexFilter(condition));
            return entity;
        }
        // MySQL treats NULLs in a UNIQUE index as distinct: a NOT NULL filter on one of the key columns is implicit.
        if (dialect.Provider == DatabaseProvider.MySql && condition.Kind == IndexConditionKindProviders.NotNull && properties.Contains(condition.Column))
        {
            entity.HasIndex(properties).IsUnique();
            return entity;
        }
        entity.HasIndex(properties);
        var existing = entity.Metadata.FindAnnotation(FunctionalIndexAnnotation)?.Value as string;
        var spec = $"{condition.Kind}|{condition.Column}|{string.Join(',', properties)}";
        entity.HasAnnotation(FunctionalIndexAnnotation, string.IsNullOrEmpty(existing) ? spec : existing + ";" + spec);
        return entity;
    }

    /// <summary>Check constraint "exactly one of the two columns is set", in the engine's SQL.</summary>
    public static EntityTypeBuilder<TEntity> HasExactlyOneOf<TEntity>(this EntityTypeBuilder<TEntity> entity, ISqlDialectProviders dialect, string name,
        string columnA, string columnB)
        where TEntity : class
    {
        entity.ToTable(t => t.HasCheckConstraint(name, dialect.ExactlyOneNotNull(columnA, columnB)));
        return entity;
    }
}
