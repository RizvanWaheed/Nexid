namespace Nexid.Common.Persistence.Providers;

/// <summary>Row filter of a partial unique index: the row is indexed only when <see cref="Column"/> is non-null (or true).</summary>
public sealed record IndexConditionProviders(IndexConditionKindProviders Kind, string Column)
{
    public static IndexConditionProviders NotNull(string column) => new(IndexConditionKindProviders.NotNull, column);

    public static IndexConditionProviders IsTrue(string column) => new(IndexConditionKindProviders.IsTrue, column);
}
