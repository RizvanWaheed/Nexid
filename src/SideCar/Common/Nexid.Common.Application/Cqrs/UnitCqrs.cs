namespace Nexid.Common.Cqrs;

/// <summary>The "no value" result of an <see cref="ICommandCqrs"/>.</summary>
public readonly record struct UnitCqrs
{
    public static readonly UnitCqrs Value;
}
