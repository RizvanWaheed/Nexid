using Nexid.Auth.Auditing;
using Nexid.Common.Cqrs;
using Nexid.Auth.Security;
using Nexid.Privacy.Application.Services;

namespace Nexid.Privacy.Application.Features.Account.PrivacyExports;

/// <summary>Handles <see cref="ExportQueryPrivacyExports"/> (GET <c>/api/account/privacy/export</c>: Download my data).</summary>
public sealed class ExportQueryHandlerPrivacyExports(ICurrentUserSecurity me, PersonalDataExporterServices exporter, IAuditPublisherAuditing audit) : IQueryHandlerCqrs<ExportQueryPrivacyExports, OutcomeCqrs>
{
    public async Task<OutcomeCqrs> HandleAsync(ExportQueryPrivacyExports query, CancellationToken ct)
    {
        var json = await exporter.BuildAsync(me.UserId, ct);
        await audit.RecordAsync(new AuditEntryAuditing("privacy.subject.exported") { TargetType = "user", TargetId = me.UserId.ToString(), Data = new { channel = "self-service" } }, ct);
        return OutcomeCqrs.File(System.Text.Encoding.UTF8.GetBytes(json), "application/json", $"my-data-{DateTime.UtcNow:yyyyMMdd}.json");
    }
}
