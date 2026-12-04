using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Nexid.Auth.Clients;
using Nexid.Common.Cqrs;
using Nexid.Privacy.Application.Abstractions;
using Nexid.Privacy.Application.Contracts;
using Nexid.Auth.SharedKernel;
using Nexid.Common.SharedKernel;

namespace Nexid.Privacy.Application.Features.Admin.PrivacyRequests;

/// <summary>Handles <see cref="GetByIdQueryPrivacyRequests"/> (GET <c>/api/admin/privacy/requests/{id:guid}</c>: Get privacy request).</summary>
public sealed class GetByIdQueryHandlerPrivacyRequests([FromKeyedServices(DataSourcesCqrs.Read)] IPrivacyDbContextAbstractions db, IDirectoryClientClientContracts directory) : IQueryHandlerCqrs<GetByIdQueryPrivacyRequests, DsarDetailViewContracts>
{
    public async Task<DsarDetailViewContracts> HandleAsync(GetByIdQueryPrivacyRequests query, CancellationToken ct)
    {
        var id = query.Id;
        var r = await db.Requests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundExceptionDomain("Request");
        var subject = r.UserId is Guid uid && await directory.GetUserAsync(uid, ct) is { } u
            ? new DsarSubjectViewContracts(u.Id, u.UserName, u.DisplayName, u.Status, u.Pseudonymized)
            : null;
        return new DsarDetailViewContracts(r.Id, r.UserId, r.SubjectEmail, r.Type, r.Status, r.Details, r.Channel, r.ReceivedAt, r.DueAt, r.CompletedAt, r.HandledBy,
            r.ResolutionNotes, r.ExportJson != null, r.ErasureRequestedAt is not null && r.Status == DsarStatusDomain.InProgress, subject);
    }
}
