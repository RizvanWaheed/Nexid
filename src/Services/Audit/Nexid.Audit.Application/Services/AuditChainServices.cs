using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Nexid.Audit.Domain;

namespace Nexid.Audit.Application.Services;

/// <summary>Tamper-evident hash chain for audit events.</summary>
public static class AuditChainServices
{
    public static readonly string Genesis = new('0', 64);

    /// <summary>PostgreSQL stores microseconds; truncate so the hashed timestamp survives the round-trip.</summary>
    public static DateTimeOffset Normalize(DateTimeOffset ts)
    {
        var utc = ts.ToUniversalTime();
        return new DateTimeOffset(utc.Ticks - utc.Ticks % 10, TimeSpan.Zero);
    }

    public static string ComputeHash(AuditEvent e)
    {
        var sb = new StringBuilder(512);
        Append(sb, e.TenantId.ToString("N"));
        Append(sb, e.Sequence.ToString(CultureInfo.InvariantCulture));
        Append(sb, e.Timestamp.UtcTicks.ToString(CultureInfo.InvariantCulture));
        Append(sb, e.Service);
        Append(sb, e.EventType);
        Append(sb, ((int)e.Outcome).ToString(CultureInfo.InvariantCulture));
        Append(sb, e.ActorType);
        Append(sb, e.ActorId);
        Append(sb, e.ActorDisplay);
        Append(sb, e.TargetType);
        Append(sb, e.TargetId);
        Append(sb, e.IpAddress);
        Append(sb, e.UserAgent);
        Append(sb, e.CorrelationId);
        Append(sb, e.SessionId);
        Append(sb, e.Data);
        Append(sb, e.PreviousHash);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    /// <summary>Length-prefixed fields make the encoding unambiguous regardless of field content.</summary>
    private static void Append(StringBuilder sb, string? value)
    {
        value ??= string.Empty;
        sb.Append(value.Length.ToString(CultureInfo.InvariantCulture)).Append(':').Append(value).Append(';');
    }
}
