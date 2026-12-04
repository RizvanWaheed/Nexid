using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Nexid.Auth.SharedKernel;
using Nexid.Audit.Domain;

namespace Nexid.Audit.Application.Services;

/// <summary>Webhook bodies (JSON or ArcSight CEF) and the HMAC signature: X-Nexid-Signature: t={unix},v1=HMAC-SHA256(secret, "{t}.{body}").</summary>
public static class WebhookPayloadsServices
{
    public static string Sign(string secret, string timestamp, string body) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{body}")));

    public static string ToJson(AuditEvent ev)
    {
        JsonNode? data = null;
        if (!string.IsNullOrEmpty(ev.Data))
        {
            try { data = JsonNode.Parse(ev.Data); } catch (JsonException) { data = ev.Data; }
        }

        return new JsonObject
        {
            ["id"] = ev.Id,
            ["tenantId"] = ev.TenantId,
            ["sequence"] = ev.Sequence,
            ["timestamp"] = ev.Timestamp,
            ["service"] = ev.Service,
            ["type"] = ev.EventType,
            ["outcome"] = ev.Outcome.ToString().ToLowerInvariant(),
            ["actor"] = new JsonObject { ["type"] = ev.ActorType, ["id"] = ev.ActorId, ["display"] = ev.ActorDisplay },
            ["target"] = new JsonObject { ["type"] = ev.TargetType, ["id"] = ev.TargetId },
            ["client"] = new JsonObject { ["ip"] = ev.IpAddress, ["userAgent"] = ev.UserAgent },
            ["correlationId"] = ev.CorrelationId,
            ["sessionId"] = ev.SessionId,
            ["data"] = data,
            ["hash"] = ev.Hash,
            ["previousHash"] = ev.PreviousHash,
        }.ToJsonString();
    }

    /// <summary>ArcSight Common Event Format, accepted natively by most SIEMs.</summary>
    public static string ToCef(AuditEvent ev)
    {
        var severity = ev.Outcome == AuditOutcomeDomain.Failure ? 7 : ev.EventType.StartsWith("admin.", StringComparison.Ordinal) ? 5 : 3;
        var ext = new StringBuilder();
        void Add(string key, string? value)
        {
            if (string.IsNullOrEmpty(value)) return;
            ext.Append(key).Append('=').Append(value.Replace("\\", "\\\\").Replace("=", "\\=").Replace("\n", "\\n").Replace("\r", "\\r")).Append(' ');
        }

        Add("rt", ev.Timestamp.ToUnixTimeMilliseconds().ToString(CultureInfo.InvariantCulture));
        Add("src", ev.IpAddress);
        Add("suser", ev.ActorDisplay ?? ev.ActorId);
        Add("suid", ev.ActorId);
        Add("duid", ev.TargetId);
        Add("cs1Label", "tenantId"); Add("cs1", ev.TenantId.ToString());
        Add("cs2Label", "targetType"); Add("cs2", ev.TargetType);
        Add("cs3Label", "hash"); Add("cs3", ev.Hash);
        Add("cs4Label", "service"); Add("cs4", ev.Service);
        Add("outcome", ev.Outcome.ToString().ToLowerInvariant());
        Add("requestClientApplication", ev.UserAgent);
        Add("externalId", ev.Sequence.ToString(CultureInfo.InvariantCulture));

        static string Header(string s) => s.Replace("\\", "\\\\").Replace("|", "\\|");
        return $"CEF:0|Nexid|Identity Platform|1.0|{Header(ev.EventType)}|{Header(ev.EventType)}|{severity}|{ext.ToString().TrimEnd()}";
    }
}
