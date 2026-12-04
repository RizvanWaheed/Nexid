using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="DownloadExportQueryPrivacyRequests"/> (GET <c>/api/admin/privacy/requests/{id:guid}/export</c>: Download the data export of a request).</summary>
public sealed class DownloadExportQueryHandlerPrivacyRequests([FromKeyedServices(DataSourcesCqrs.Read)] IPrivacyDbContextAbstractions db, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<DownloadExportQueryPrivacyRequests, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(DownloadExportQueryPrivacyRequests query, CancellationToken ct)
    {
        var id = query.Id;
        var r = await db.Requests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Request");
        if (r.ExportJson is null) throw new NotFoundExceptionDomain("Export");
        await audit.RecordAsync(new AuditEntryAuditing("privacy.dsar.export_downloaded") { TargetType = "dsar", TargetId = id.ToString() }, ct);
        return OutcomeCqrs.File(Encoding.UTF8.GetBytes(r.ExportJson), "application/json", $"dsar-{id:N}.json");
    }
}
