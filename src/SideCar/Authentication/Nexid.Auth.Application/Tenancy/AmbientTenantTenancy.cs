namespace Nexid.Auth.Tenancy;

/// <summary>Async-flowing tenant id so outgoing service calls carry the tenant even from background workers.</summary>
public static class AmbientTenantTenancy
{
    private static readonly AsyncLocal<Guid?> Value = new();

    public static Guid? Current
    {
        get => Value.Value;
        set => Value.Value = value;
    }
}
