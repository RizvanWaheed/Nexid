using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.EntityFrameworkCore;
using Nexid.Auth;
using Nexid.Auth.Clients;
using Nexid.Common.Deployment;
using Nexid.Privacy.Application.Abstractions;

namespace Nexid.Privacy.Application.Services;

/// <summary>
/// Builds the access/portability export by fanning out to every service that holds personal data
/// (GET /internal/privacy/export/{userId}). An unavailable holder fails the export instead of producing an incomplete one.
/// Holders whose module is not deployed (Nexid:Modules) hold no data here and are listed under <c>notDeployed</c>.
/// </summary>
public sealed class PersonalDataExporterServices(IInternalJsonClientClientContracts fanout, IPrivacyDbContextAbstractions db, DeployedModulesDeployment modules,
    TimeProvider time, Nexid.Auth.Tenancy.ITenantContextTenancy tenantContext)
{
    private static readonly JsonSerializerOptions Indented = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public async Task<string> BuildAsync(Guid userId, CancellationToken ct = default)
    {
        var holders = ServiceNames.PersonalDataHolders.Where(modules.IsDeployed).ToList();
        var tasks = holders.ToDictionary(s => s, s => fanout.GetAsync(s, $"internal/privacy/export/{userId}", ct));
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
            // Data residency: where the organisation's personal data is stored and processed (null: no region configured).
            ["dataRegion"] = tenantContext.Tenant?.DataResidency.Region,
            ["notDeployed"] = new JsonArray(ServiceNames.PersonalDataHolders.Except(holders).Select(s => (JsonNode?)JsonValue.Create(s)).ToArray()),
        };
        foreach (var (service, task) in tasks)
            root[service] = (await task) is { } element ? JsonNode.Parse(element.GetRawText()) : null;

        root[ServiceNames.Privacy] = JsonSerializer.SerializeToNode(new
        {
            privacyRequests = await db.Requests.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.ReceivedAt)
                .Select(r => new { type = r.Type.ToString(), status = r.Status.ToString(), r.Channel, r.ReceivedAt, r.CompletedAt }).ToListAsync(ct),
            consents = await db.Records.AsNoTracking().Where(r => r.UserId == userId).OrderByDescending(r => r.RecordedAt)
                .Select(r => new { purpose = r.PurposeKey, version = r.PurposeVersion, r.Granted, r.Source, r.RecordedAt, r.IpAddress }).ToListAsync(ct),
        }, Indented);
        return root.ToJsonString(Indented);
    }
}
