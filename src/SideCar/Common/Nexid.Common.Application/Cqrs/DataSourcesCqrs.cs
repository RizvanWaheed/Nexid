namespace Nexid.Common.Cqrs;

/// <summary>Service keys for the DbContext a handler should use.</summary>
public static class DataSourcesCqrs
{
    /// <summary>
    /// Read-only DbContext (no tracking) on <c>ConnectionStrings:NexidRead</c> when configured, for example an Always On
    /// readable secondary or a PostgreSQL/MySQL/Oracle replica. Falls back to the primary database when not configured.
    /// </summary>
    public const string Read = "nexid:read";
}
