using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Privacy.Application.Abstractions;

namespace Nexid.Privacy.Application.Services;

/// <summary>
/// Builds the access/portability export by fanning out to every service that holds personal data
/// (GET /internal/privacy/export/{userId}). An unavailable holder fails the export instead of producing an incomplete one.
/// </summary>
public sealed class PersonalDataExporterServices(IInternalJsonClientClientContracts fanout, IPrivacyDbContextAbstractions db, TimeProvider time)
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<string> BuildAsync(Guid userId, CancellationToken ct = default)
    {
        var tasks = ServiceNames.PersonalDataHolders.ToDictionary(s => s, s => fanout.GetAsync(s, $"internal/privacy/export/{userId}", ct));
        try
        {
            await Task.WhenAll(tasks.Values);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            var failed = tasks.Where(t => t.Value.IsFaulted).Select(t => t.Key);
            throw new Nexid.Auth.SharedKernel.RemoteServiceExceptionDomain(ServiceNames.Privacy, 503, "export_incomplete",
                $"The export could not be completed ({string.Join(", ", failed)} unavailable). Try again shortly. {ex.Message}");
        }

        var root = new JsonObject
        {
            ["generatedAt"] = time.GetUtcNow(),
            ["legalBasis"] = "LGPD art. 18, II and V (access and portability)",
            ["subjectId"] = userId,
        };
        foreach (var (service, task) in tasks)
            root[service] = (await task) is { } element ? JsonNode.Parse(element.GetRawText()) : null;

        root[ServiceNames.Privacy] = JsonSerializer.SerializeToNode(new
        {
            privacyRequests = await db.Requests.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.ReceivedAt)
                .Select(r => new { type = r.Type.ToString(), status = r.Status.ToString(), r.Channel, r.ReceivedAt, r.CompletedAt }).ToListAsync(ct),
        }, Indented);
        return root.ToJsonString(Indented);
    }
}
