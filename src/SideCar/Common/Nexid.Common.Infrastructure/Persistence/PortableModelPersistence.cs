using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MySql.EntityFrameworkCore.Extensions;
using Nexid.Common.Persistence.Providers;

namespace Nexid.Common.Persistence;

/// <summary>
/// Makes one EF Core model valid and equivalent on PostgreSQL, SQL Server, Oracle and MySQL. Applied at the end of
/// <c>OnModelCreating</c> of every service context:
/// <list type="bullet">
/// <item>Oracle/MySQL: tables are prefixed with the service name (<c>directory_Users</c>) instead of living in a schema.</item>
/// <item>Indexed strings without a declared length get the engine's index-safe length (SQL Server/Oracle 450, MySQL 255).</item>
/// <item>MySQL: index keys over 3072 bytes are brought under the limit by storing long identifier columns as ASCII.</item>
/// <item>Oracle/MySQL: primitive collections (<c>List&lt;string&gt;</c>) are stored as JSON text.</item>
/// <item>Oracle: long free-text columns (payloads, metadata, certificates…) are NCLOB, not the default NVARCHAR2(2000).</item>
/// </list>
/// </summary>
public static partial class PortableModelPersistence
{
    private const int MySqlMaxKeyBytes = 3072;

    /// <summary>Conventions that must be set before the model is built (type-wide value conversions).</summary>
    public static void ConfigureConventions(ModelConfigurationBuilder builder, ISqlDialectProviders dialect)
    {
        if (dialect.Provider == DatabaseProvider.MySql)
        {
            builder.Properties<DateTimeOffset>().HaveConversion<UtcDateTimeOffsetConverterPersistence>();
            builder.Properties<DateTimeOffset?>().HaveConversion<UtcDateTimeOffsetConverterPersistence>();
        }
    }

    public static void Apply(ModelBuilder builder, ISqlDialectProviders dialect, string defaultSchema)
    {
        var entities = builder.Model.GetEntityTypes().Where(e => !e.IsMappedToJson()).ToList();
        if (!dialect.SupportsPrimitiveCollections) ConvertPrimitiveCollections(builder, entities);
        if (dialect.MaxIndexedStringLength is int indexed) BoundIndexedStrings(entities, indexed);
        if (dialect.Provider == DatabaseProvider.MySql) FitMySqlKeys(builder, entities);
        if (dialect.LargeTextStoreType is { } largeText) UseLargeText(entities, largeText);
        if (!dialect.SupportsSchemas) PrefixTables(entities, dialect, defaultSchema);
    }

    private static readonly Type[] CollectionElementTypes = [typeof(string), typeof(Guid), typeof(int), typeof(long)];

    private static void ConvertPrimitiveCollections(ModelBuilder builder, IEnumerable<IMutableEntityType> entities)
    {
        foreach (var entity in entities.Where(e => !e.IsOwned()))
        {
            foreach (var clr in entity.ClrType.GetProperties().Where(p => p.CanRead && p.CanWrite))
            {
                var t = clr.PropertyType;
                var element = t.IsArray ? t.GetElementType()
                    : t.IsGenericType && t.GetGenericTypeDefinition() == typeof(List<>) ? t.GenericTypeArguments[0] : null;
                if (element is null || !CollectionElementTypes.Contains(element)) continue;
                if (entity.FindNavigation(clr.Name) is not null || entity.FindSkipNavigation(clr.Name) is not null) continue;
                if (entity.FindProperty(clr.Name) is null) continue; // ignored, or mapped by a navigation
                var converter = (ValueConverter)Activator.CreateInstance(typeof(JsonValueConverterPersistence<>).MakeGenericType(t))!;
                var comparer = (Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer)Activator.CreateInstance(typeof(JsonValueComparerPersistence<>).MakeGenericType(t))!;
                builder.Entity(entity.ClrType).Property(t, clr.Name).HasConversion(converter, comparer);
            }
        }
    }

    private static IEnumerable<IMutableProperty> KeyedProperties(IMutableEntityType entity) =>
        entity.GetDeclaredIndexes().SelectMany(i => i.Properties)
            .Concat(entity.GetDeclaredKeys().SelectMany(k => k.Properties))
            .Concat(entity.GetDeclaredForeignKeys().SelectMany(f => f.Properties))
            .Distinct();

    private static void BoundIndexedStrings(IEnumerable<IMutableEntityType> entities, int length)
    {
        foreach (var entity in entities)
            foreach (var property in KeyedProperties(entity).Where(p => p.ClrType == typeof(string) && p.GetMaxLength() is null && p.GetColumnType() is null))
                property.SetMaxLength(length);
        // A foreign key column must match its principal key column.
        foreach (var entity in entities)
            foreach (var fk in entity.GetDeclaredForeignKeys())
                for (var i = 0; i < fk.Properties.Count; i++)
                    if (fk.Properties[i].ClrType == typeof(string) && fk.PrincipalKey.Properties[i].GetMaxLength() is int principal)
                        fk.Properties[i].SetMaxLength(principal);
    }

    private static int KeyBytes(IMutableProperty p, ISet<IMutableProperty> ascii)
    {
        var t = Nullable.GetUnderlyingType(p.ClrType) ?? p.ClrType;
        if (t == typeof(string)) return (p.GetMaxLength() ?? 255) * (ascii.Contains(p) ? 1 : 4);
        if (t == typeof(Guid)) return 36 * 4;
        if (t == typeof(DateTimeOffset) || t == typeof(DateTime) || t == typeof(long) || t == typeof(double)) return 8;
        if (t == typeof(byte[])) return p.GetMaxLength() ?? 255;
        return 4;
    }

    private static void FitMySqlKeys(ModelBuilder builder, IEnumerable<IMutableEntityType> entities)
    {
        var ascii = new HashSet<IMutableProperty>();
        foreach (var entity in entities)
        {
            var keys = entity.GetDeclaredIndexes().Select(i => (Name: i.GetDatabaseName() ?? "index", i.Properties))
                .Concat(entity.GetDeclaredKeys().Select(k => (Name: "primary/unique key", k.Properties)));
            foreach (var (name, properties) in keys)
            {
                foreach (var candidate in properties.Where(p => p.ClrType == typeof(string) && (p.GetMaxLength() ?? 255) > 191)
                             .OrderByDescending(p => p.GetMaxLength() ?? 255))
                {
                    if (properties.Sum(p => KeyBytes(p, ascii)) <= MySqlMaxKeyBytes) break;
                    ascii.Add(candidate);
                }
                var bytes = properties.Sum(p => KeyBytes(p, ascii));
                if (bytes > MySqlMaxKeyBytes)
                    throw new InvalidOperationException(
                        $"MySQL index {name} on {entity.DisplayName()} needs {bytes} bytes (limit {MySqlMaxKeyBytes}). Reduce the column lengths.");
            }
        }
        foreach (var property in ascii)
        {
            if (property.DeclaringType is not IMutableEntityType owner || owner.IsOwned()) continue;
            // Identifiers (URIs, entity IDs, cache keys) compared byte-for-byte, like PostgreSQL's default collation.
            builder.Entity(owner.ClrType).Property(property.Name).ForMySQLHasCharset("ascii").ForMySQLHasCollation("ascii_bin");
        }
    }

    [GeneratedRegex("(Payload|Data|Json|Xml|Metadata|Certificate|Certificates|Body|Error|Content|Document|Html|Template|Pem|Chain|Properties|Permissions|Requirements|RedirectUris|Settings|Descriptions|DisplayNames|Resources|Scopes|Description|UserAgent|Claims|Attributes|Options|Snapshot|Notes|Comment)$")]
    private static partial Regex LargeTextName();

    private static void UseLargeText(IEnumerable<IMutableEntityType> entities, string storeType)
    {
        foreach (var entity in entities)
        {
            var keyed = KeyedProperties(entity).ToHashSet();
            foreach (var property in entity.GetDeclaredProperties())
            {
                if (property.ClrType != typeof(string) && property.GetValueConverter() is null) continue;
                if (property.GetMaxLength() is not null || property.GetColumnType() is not null || keyed.Contains(property)) continue;
                var converted = property.GetValueConverter()?.ProviderClrType == typeof(string);
                if (converted || (property.ClrType == typeof(string) && LargeTextName().IsMatch(property.Name)))
                    property.SetColumnType(storeType);
            }
        }
    }

    private static void PrefixTables(IEnumerable<IMutableEntityType> entities, ISqlDialectProviders dialect, string defaultSchema)
    {
        foreach (var entity in entities.Where(e => e.FindOwnership() is null && e.BaseType is null && e.GetTableName() is not null && e.GetViewName() is null))
        {
            var (schema, table) = dialect.MapTable(entity.GetSchema() ?? defaultSchema, entity.GetTableName()!);
            entity.SetSchema(schema);
            entity.SetTableName(table);
        }
    }
}
